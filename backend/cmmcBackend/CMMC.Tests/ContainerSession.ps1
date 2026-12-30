#requires -Version 7.2
# Ejecutar en un proceso pwsh independiente desde backend/cmmcBackend.
[CmdletBinding()]
param([string]$Image = 'cmmc-ci')

$ErrorActionPreference = 'Stop'
$apiId = $null
$dbId = $null
$stage = 'Inicio'
function New-CmmcSecret { [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(28)) }
function New-CmmcCertificate {
    $key=[Security.Cryptography.RSA]::Create(3072)
    $request=[Security.Cryptography.X509Certificates.CertificateRequest]::new('CN=local-cmmc',$key,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
    $certificate=$request.CreateSelfSigned([DateTimeOffset]::UtcNow.AddMinutes(-2),[DateTimeOffset]::UtcNow.AddDays(1))
    [Convert]::ToBase64String($certificate.Export([Security.Cryptography.X509Certificates.X509ContentType]::Pfx))
}
function Get-TestTotp {
    $bytes=[System.Collections.Generic.List[byte]]::new()
    $bits=0;$buffer=0
    foreach ($c in $setup.sharedKey.ToUpperInvariant().ToCharArray()) {
     $buffer=(($buffer -shl 5) -bor 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567'.IndexOf($c)) -band 65535
     $bits+=5
     if ($bits -ge 8) {$bits-=8;$bytes.Add(($buffer -shr $bits) -band 255)}
    }
    $step=[long][math]::Floor([DateTimeOffset]::UtcNow.ToUnixTimeSeconds()/30)
    $digest=[Security.Cryptography.HMACSHA1]::HashData($bytes.ToArray(),[BitConverter]::GetBytes([Net.IPAddress]::HostToNetworkOrder($step)))
    $offset=$digest[19] -band 15
    $digits=[Net.IPAddress]::NetworkToHostOrder([BitConverter]::ToInt32($digest,$offset)) -band 2147483647
    ($digits%1000000).ToString('D6')
}
$dbContainer = 'cmmc-test-' + [guid]::NewGuid().ToString('N')
$env:POSTGRES_PASSWORD=New-CmmcSecret
$dbId=docker run -d --rm --name $dbContainer -e POSTGRES_PASSWORD -e POSTGRES_DB=cmmcDB_DEV -p 127.0.0.1::5432 -p 127.0.0.1::8080 postgres:18
if ($LASTEXITCODE) { throw 'PostgreSQL no inició' }
try {
    $dbPort = (docker port $dbId 5432/tcp).Split(':')[-1]
    $apiPort = (docker port $dbId 8080/tcp).Split(':')[-1]
    if (!$dbPort -or !$apiPort) { throw 'Faltan puertos de loopback' }
    $stage='Preparar PostgreSQL'
    for ($i=0;$i -lt 32;$i++) {docker exec $dbContainer pg_isready -U postgres -d cmmcDB_DEV -h 127.0.0.1 | Out-Null; if (!$LASTEXITCODE){break}; Start-Sleep -Milliseconds 450}
    $env:ConnectionStrings__CmmcDatabaseDirect="Host=127.0.0.1;Port=${dbPort};Database=cmmcDB_DEV;Username=postgres;Password=$env:POSTGRES_PASSWORD"
    $stage='Aplicar migración'
    foreach ($attempt in 1,2) {
        $result=dotnet ef database update --configuration Release --no-build --context PostgresContext --project CMMC.Infrastructure --startup-project CMMC.API 2>&1
        if ($LASTEXITCODE) { throw $stage }
        Write-Output 'EF completado en el contenedor temporal'
    }
    $stage='Permisos de la API'
    $apiKey=New-CmmcSecret
    "CREATE ROLE cmmc_api LOGIN PASSWORD '$apiKey';" | docker exec -i $dbContainer psql -v ON_ERROR_STOP=1 -U postgres -d cmmcDB_DEV 2>&1 | Out-Null
    if($LASTEXITCODE){throw 'Alta de rol'}
    Get-Content -Raw ../../scripts/grant-runtime.sql | docker exec -i $dbContainer psql -v ON_ERROR_STOP=1 -U postgres -d cmmcDB_DEV | Out-Null
    if($LASTEXITCODE){throw 'Permisos de rol'}
    $env:ConnectionStrings__CmmcDatabase="Host=127.0.0.1;Port=$dbPort;Database=cmmcDB_DEV;Username=cmmc_api;Password=$apiKey"
    Remove-Item Env:ConnectionStrings__CmmcDatabaseDirect
    $env:ASPNETCORE_ENVIRONMENT='Production'
    $env:Database__Provider='PostgreSql'
    $env:Deployment__Branch='dev'
    $env:VERCEL_ENV='preview'
    $env:VERCEL_GIT_COMMIT_REF='dev'
    $env:Deployment__ProxySecret=New-CmmcSecret
    $env:Security__Jwt__CertificateBase64=New-CmmcCertificate
    $env:Security__DataProtection__CertificateBase64=New-CmmcCertificate
    $env:Security__Jwt__Issuer='https://localhost:4200'
    $env:Security__Jwt__Audience='cmmc-local-test'
    $env:Frontend__AllowedOrigins__0='https://localhost:4200'
    $env:Security__AuthRequestsPerMinute='150'
    foreach ($role in 'superadmin','admin','supervisor','operador','consulta') {foreach ($suffix in '01','02') {[Environment]::SetEnvironmentVariable("Security__Bootstrap__Accounts__$role$suffix",(New-CmmcSecret))}}
    $stage='Inicialización de cuentas'
    foreach ($attempt in 1,2) {
      $result=dotnet CMMC.API/bin/Release/net11.0/CMMC.API.dll --seed-security 2>&1
      if ($LASTEXITCODE) {throw $stage}
    }
    $total = docker exec $dbContainer psql -U postgres -d cmmcDB_DEV -Atc 'SELECT count(*) FROM "AspNetUsers" WHERE "MustChangePassword";'
    if ($total -ne 10) {throw 'Se esperaban diez cuentas iniciales'}
    $env:ConnectionStrings__CmmcDatabase=$env:ConnectionStrings__CmmcDatabase.Replace("Port=$dbPort;",'Port=5432;')
    if ($LASTEXITCODE) { throw 'Falló el inventario de la base temporal' }
    $stage='Contenedor de API'
    $runArgs=@('run','-d','--rm','--network',"container:$dbContainer",'-e','ConnectionStrings__CmmcDatabase','-e','Database__Provider','-e','Deployment__Branch','-e','VERCEL_ENV','-e','VERCEL_GIT_COMMIT_REF','-e','Deployment__ProxySecret','-e','Security__Jwt__CertificateBase64','-e','Security__DataProtection__CertificateBase64','-e','Security__Jwt__Issuer','-e','Security__Jwt__Audience','-e','Frontend__AllowedOrigins__0','-e','Security__AuthRequestsPerMinute',$image)
    function Start-CmmcCheck {
        $script:apiId=docker @runArgs
        if ($LASTEXITCODE) {throw 'API'}
        for ($i=0;$i -lt 35;$i++) {try { $ready=Invoke-WebRequest "http://127.0.0.1:$apiPort/health/ready" -TimeoutSec 3; if ($ready.StatusCode -eq 200) {break} } catch {Start-Sleep -Milliseconds 450} }
        if (!$ready) { throw 'Readiness' }
        docker exec $script:apiId dotnet CMMC.API.dll --check-live
        if ($LASTEXITCODE) {throw 'Liveness'}
        Write-Output 'live ready 200'
    }
    Start-CmmcCheck
    $headers=@{'X-CMMC-Proxy'=$env:Deployment__ProxySecret;'X-CMMC-Client-IP'='127.0.0.1';'X-CMMC-CSRF'='1';Origin='https://localhost:4200'}
    function Invoke-CmmcTest($endpoint,$method,$inputBody,$expected) {
    $opts=@{Uri="http://127.0.0.1:$apiPort/api/$endpoint";Headers=$headers;Method=$method;SkipHttpErrorCheck=$true;TimeoutSec=15}
    if ($inputBody) {$opts.Body=($inputBody | ConvertTo-Json -Compress); $opts.ContentType='application/json'}
    $res=Invoke-WebRequest @opts
    if ($res.StatusCode -ne $expected) { $script:stage="$endpoint HTTP $($res.StatusCode), esperado $expected"; throw $stage }
    return $res
    }
    $stage='Autenticación'
    $invalidLogin = @{login='sin-cuenta';password=(New-CmmcSecret)}
    $null=Invoke-CmmcTest 'auth/login' POST $invalidLogin 401
    $null=Invoke-CmmcTest 'auth/refresh' POST @{} 401
    $headers.Origin='https://other.invalid'
    $null=Invoke-CmmcTest 'auth/login' POST $invalidLogin 403
    $null=Invoke-CmmcTest 'auth/refresh' POST @{} 403
    $headers.Origin='https://localhost:4200'
    $null=Invoke-CmmcTest 'auth/2fa/verify' POST @{challenge=('a'*43);code='123456';recovery=$false} 401
    $initial=$env:Security__Bootstrap__Accounts__superadmin01
    $login=Invoke-CmmcTest 'auth/login' POST @{login='superadmin01';password=$initial} 200
    $headers.Authorization='Bearer '+($login.Content | ConvertFrom-Json).accessToken
    $null=Invoke-CmmcTest 'users' GET $null 403
    $pass=New-CmmcSecret
    $null=Invoke-CmmcTest 'auth/change-password' POST @{currentPassword=$initial;password=$pass} 204
    $null=Invoke-CmmcTest 'auth/me' GET $null 401
    $headers.Remove('Authorization')
    $login=Invoke-CmmcTest 'auth/login' POST @{login='superadmin01@cmmc.test';password=$pass} 200
    $headers.Authorization='Bearer '+($login.Content | ConvertFrom-Json).accessToken
    $cookie=$login.Headers['Set-Cookie'][0].Split(';')[0]
    foreach ($endpoint in 'auth/me','roles','users','users/hierarchy','audit','permissions','system/status') { $null=Invoke-CmmcTest $endpoint GET $null 200; Write-Output "$endpoint 200" }
    # Los cambios de administración se ejercitan exclusivamente en la base efímera.
    $stage='Administración'
    function Read-CmmcResource($path) {
        (Invoke-CmmcTest $path GET $null 200).Content | ConvertFrom-Json
    }
    $actor = Read-CmmcResource 'auth/me'
    $absent = [guid]::NewGuid()
    foreach ($path in "users/$absent","roles/$absent","users/$absent/subordinates","audit/9223372036854775807") {
        $null = Invoke-CmmcTest $path GET $null 404
    }
    $null = Invoke-CmmcTest "sessions/$absent" DELETE $null 404
    $null = Invoke-CmmcTest "users/$($actor.id)/status" PATCH @{active=$false} 403
    $roles = (Read-CmmcResource 'roles').items
    $fixed = $roles | Where-Object system | Sort-Object level -Descending | Select-Object -First 1
    $null = Invoke-CmmcTest "roles/$($fixed.id)/status" PATCH @{active=$false} 409
    $null = Invoke-CmmcTest 'roles' POST @{name='NO ADMITE ESPACIOS';displayName='Temporal';level=10} 400
    $roleData = @{name='CMMC_TEMP';displayName='Prueba local';level=10}
    $roleId = ((Invoke-CmmcTest 'roles' POST $roleData 201).Content | ConvertFrom-Json).id
    $roleData.displayName = 'Consulta temporal'
    $null = Invoke-CmmcTest "roles/$roleId" PUT $roleData 204
    $null = Invoke-CmmcTest "roles/$roleId/permissions" PUT @{permissions=@('Sessions.ReadOwn')} 204
    if ('Sessions.ReadOwn' -notin (Read-CmmcResource "roles/$roleId/permissions")) {throw 'Falta el permiso'}
    $member = @{
        userName='pruebaCI';email='ci@example.test';firstName='Test';lastName='CI'
        managerUserId=$actor.id;password=(New-CmmcSecret)
    }
    $memberId = ((Invoke-CmmcTest 'users' POST $member 201).Content | ConvertFrom-Json).id
    $invalid = $member.Clone()
    $invalid.userName='demo@invalid'
    $null = Invoke-CmmcTest 'users' POST $invalid 400
    $null = Invoke-CmmcTest "users/$memberId/roles" PUT @{roleIds=@($absent)} 400
    $null = Invoke-CmmcTest "users/$memberId/manager" PUT @{managerUserId=$memberId} 409
    $null = Invoke-CmmcTest "users/$memberId/manager" PUT @{managerUserId=$actor.id} 204
    $null = Invoke-CmmcTest "users/$memberId/permissions" PUT @{permission='Unknown.Action';granted=$true} 403
    $null = Invoke-CmmcTest "users/$memberId" PUT @{firstName='Test';lastName='API';email=$member.email} 204
    $null = Invoke-CmmcTest "users/$memberId/roles" PUT @{roleIds=@($roleId)} 204
    $null = Invoke-CmmcTest "users/$memberId/permissions" PUT @{permission='Audit.ReadOwn';granted=$true} 204
    if ($memberId -notin (Read-CmmcResource "roles/$roleId/members")) {throw 'Falta el miembro'}
    foreach ($resource in "users/$memberId","users/$memberId/permissions","users/$memberId/sessions",
        "users/$memberId/subordinates","roles/$roleId","roles/$roleId/history","audit/users/$memberId",
        'sessions','audit/statistics','audit/export','audit/me','settings','users?search=pruebaCI&active=true') {
        $null = Read-CmmcResource $resource
    }
    $row = (Read-CmmcResource 'audit?limit=1').items[0]
    if ((Read-CmmcResource "audit/$($row.id)").id -ne $row.id) {throw 'Auditoría inconsistente'}
    $null = Invoke-CmmcTest 'settings' PUT @{name='Empresa de prueba'} 204
    if ((Read-CmmcResource 'settings').name -ne 'Empresa de prueba') {throw 'Configuración no guardada'}
    $null = Invoke-CmmcTest "users/$memberId/reset-password" POST @{password=(New-CmmcSecret)} 204
    $null = Invoke-CmmcTest "users/$memberId/roles" PUT @{roleIds=@()} 204
    if ($memberId -in (Read-CmmcResource "roles/$roleId/members")) {throw 'Rol revocado aún asignado'}
    foreach ($failure in 1..5) {
        $null = Invoke-CmmcTest 'auth/login' POST @{login=$member.userName;password=(New-CmmcSecret)} 401
    }
    $null = Invoke-CmmcTest 'auth/change-password' POST @{currentPassword=(New-CmmcSecret);password=(New-CmmcSecret)} 400
    $null = Invoke-CmmcTest "users/$memberId/permissions" PUT @{permission='Audit.ReadOwn';granted=$false} 204
    $null = Invoke-CmmcTest 'auth/2fa/setup' POST @{password=(New-CmmcSecret)} 403
    foreach ($resource in "users/$memberId","roles/$roleId") {
        foreach ($active in $false,$true) {
            $null = Invoke-CmmcTest "$resource/status" PATCH @{active=$active} 204
            if ((Read-CmmcResource $resource).active -ne $active) { throw 'Estado inesperado' }
        }
    }
    Write-Output 'Administración, jerarquía, miembros y auditoría correctos'
    $stage='Reinicio'
    $keys = docker exec $dbContainer psql -U postgres -d cmmcDB_DEV -Atc 'SELECT count(*) FROM "DataProtectionKeys" WHERE "Xml" LIKE ''%encryptedSecret%'' AND "Xml" NOT LIKE ''%<masterKey%'';'
    if ([int]$keys -lt 1) {throw 'Falta protección de claves'}
    $null = Invoke-WebRequest "http://127.0.0.1:$apiPort/swagger/index.html"
    $null = Invoke-WebRequest "http://127.0.0.1:$apiPort/openapi/v1.json"
    $setup=(Invoke-CmmcTest 'auth/2fa/setup' POST @{password=$pass} 200).Content | ConvertFrom-Json
    docker stop $apiId | Out-Null
    Start-CmmcCheck
    $null=Invoke-CmmcTest 'auth/me' GET $null 200
    $headers.Cookie=$cookie
    $refresh=Invoke-CmmcTest 'auth/refresh' POST @{} 200
    if ($refresh.Headers['Set-Cookie'][0].Split(';')[0] -eq $cookie) {throw 'Rotación'}
    $headers.Authorization='Bearer '+($refresh.Content | ConvertFrom-Json).accessToken
    $null=Invoke-CmmcTest 'auth/logout' POST @{} 204
    $null=Invoke-CmmcTest 'auth/me' GET $null 401
    Write-Output 'JWT persistente, refresh rotado, logout y revocación verificados'
    $headers.Remove('Authorization')
    $headers.Remove('Cookie')
    $stage='Reutilización de refresh revoca la sesión'
    $body=@{login='superadmin01';password=$pass;remember=$true}
    $old=Invoke-CmmcTest 'auth/login' POST $body 200
    $headers.Cookie=$old.Headers['Set-Cookie'][0].Split(';')[0]
    $renewed=Invoke-CmmcTest 'auth/refresh' POST @{} 200
    $null=Invoke-CmmcTest 'auth/refresh' POST @{} 401
    $headers.Authorization='Bearer '+($renewed.Content|ConvertFrom-Json).accessToken
    $null=Invoke-CmmcTest 'auth/me' GET $null 401
    $headers.Remove('Cookie')
    $headers.Remove('Authorization')
    $stage='TOTP temporal'
    $headers.Authorization='Bearer '+((Invoke-CmmcTest 'auth/login' POST $body 200).Content|ConvertFrom-Json).accessToken
    $codes=(Invoke-CmmcTest 'auth/2fa/enable' POST @{password=$pass;code=(Get-TestTotp)} 200).Content|ConvertFrom-Json
    foreach ($op in 'recovery-codes','disable') {
        $headers.Remove('Authorization')
        $challenge=((Invoke-CmmcTest 'auth/login' POST $body 202).Content|ConvertFrom-Json).challenge
        $null=Invoke-CmmcTest 'auth/2fa/verify' POST @{challenge=$challenge;code='no-valido';recovery=$true} 401
        $verify=@{challenge=$challenge;code=(Get-TestTotp);recovery=$false}
        if ($op -eq 'disable') {$verify.recovery=$true;$verify.code=$codes.codes[0]}
        $headers.Authorization='Bearer '+((Invoke-CmmcTest 'auth/2fa/verify' POST $verify 200).Content|ConvertFrom-Json).accessToken
        $codes=(Invoke-CmmcTest "auth/2fa/$op" POST @{password=$pass;code=(Get-TestTotp)} $(if($op -eq 'disable'){204}else{200})).Content|ConvertFrom-Json
    }
    $headers.Remove('Authorization')
    $headers.Authorization='Bearer '+((Invoke-CmmcTest 'auth/login' POST $body 200).Content|ConvertFrom-Json).accessToken
    $null=Invoke-CmmcTest 'auth/logout-all' POST @{} 204
    $headers.Remove('Authorization')
    Write-Output 'TOTP, código de recuperación y logout global correctos'
    $stage='Comprobación de cuentas'
    function Login-CmmcFixture($loginName, $credential) {
        $headers.Remove('Authorization')
        $res = Invoke-CmmcTest 'auth/login' POST @{login=$loginName;password=$credential} 200
        $headers.Authorization = 'Bearer ' + ($res.Content | ConvertFrom-Json).accessToken
    }
    foreach ($role in 'superadmin','admin','supervisor','operador','consulta') {
        foreach ($suffix in '01','02') {
            $name = $role + $suffix
            if ($name -eq 'superadmin01') {continue}
            $initial = [Environment]::GetEnvironmentVariable("Security__Bootstrap__Accounts__$name")
            Login-CmmcFixture $name $initial
            $me = (Invoke-CmmcTest 'auth/me' GET $null 200).Content | ConvertFrom-Json
            if (!$me.mustChangePassword -or $me.roles.Count -ne 1) { throw 'Estado inicial inválido' }
            $null = Invoke-CmmcTest 'users' GET $null 403
            $updated = New-CmmcSecret
            $null = Invoke-CmmcTest 'auth/change-password' POST @{currentPassword=$initial;password=$updated} 204
            $null = Invoke-CmmcTest 'auth/me' GET $null 401
            Login-CmmcFixture $name $updated
            if ($name -eq 'consulta01') {
                $null = Invoke-CmmcTest 'roles' GET $null 403
                $null = Invoke-CmmcTest 'settings' PUT @{name='Prohibido'} 403
                $null = Invoke-CmmcTest 'audit/export' GET $null 403
                $null = Invoke-CmmcTest 'permissions' GET $null 403
                $null = Invoke-CmmcTest 'sessions' GET $null 200
                $null = Invoke-CmmcTest "users/$($actor.id)/sessions" GET $null 404
            }
            if ($name -eq 'admin01') {
                $null = Invoke-CmmcTest "users/$($actor.id)" GET $null 404
                $null = Invoke-CmmcTest "users/$memberId/sessions" GET $null 404
                $null = Invoke-CmmcTest 'settings' PUT @{name='Prohibido'} 403
            }
            $null = Invoke-CmmcTest 'users' GET $null $(if ($role -in 'operador','consulta') {403} else {200})
            $null = Invoke-CmmcTest 'audit/me' GET $null 200
            $null = Invoke-CmmcTest 'auth/logout' POST @{} 204
            $null = Invoke-CmmcTest 'auth/me' GET $null 401
        }
    }
    $count = docker exec $dbContainer psql -U postgres -d cmmcDB_DEV -Atc 'SELECT count(distinct "ActorUserId") FROM "AuditLogs" WHERE "Action" = ''Logout'';'
    if ([int]$count -ne 10) {throw 'Falta auditoría de cierre para uno o más usuarios'}
    Write-Output 'Diez usuarios, permisos, cambio obligatorio, cierre y auditoría verificados'
} catch {
    Write-Host "Falló $stage. $($_.Exception.GetType().Name)"
    exit 1
} finally {
    if ($apiId -match '^[0-9a-f]{64}$') {docker stop $apiId 2>$null | Out-Null}
    if ($dbId -match '^[0-9a-f]{64}$') {docker stop $dbId | Out-Null}
}
