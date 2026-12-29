#requires -Version 7.2
$ErrorActionPreference = 'Stop'
function Save-CmmcConnection([string]$branch, [string]$database) {
    $secret = Read-Host "URI PostgreSQL directa de Neon para $database (pooling desactivado)" -AsSecureString
    try {
        $value = ([pscredential]::new('neon', $secret)).GetNetworkCredential().Password
        $uri = $null
        if (-not [uri]::TryCreate($value, [UriKind]::Absolute, [ref]$uri) -or
            $uri.Scheme -notin 'postgres', 'postgresql' -or $uri.Port -notin -1,5432 -or
            $uri.Host -notmatch '^ep-[a-z0-9-]+\.[a-z0-9.-]+\.neon\.tech$' -or
            $uri.Host -match '-pooler\.' -or $uri.AbsolutePath -cne "/$database" -or
            $uri.UserInfo -notmatch '^[^:]+:.+$') {
            throw 'Revisá el proyecto, la base y el endpoint directo.'
        }
        $account, $password = $uri.UserInfo.Split(':', 2)
        $builder = [System.Data.Common.DbConnectionStringBuilder]::new()
        $builder['Host'] = $uri.Host
        $builder['Database'] = $database
        $builder['Username'] = [uri]::UnescapeDataString($account)
        $builder['Password'] = [uri]::UnescapeDataString($password)
        $builder['SSL Mode'] = 'VerifyFull'
        $builder['Channel Binding'] = 'Require'
        @{ 'ConnectionStrings:CmmcDatabaseDirect' = $builder.ConnectionString } |
            ConvertTo-Json -Compress | dotnet user-secrets set --id "cmmc-neon-$branch" *> $null
        if ($LASTEXITCODE) { throw 'No se pudo guardar la conexión en User Secrets.' }
        Write-Host "$database guardada localmente. Falta verificar el acceso."
    } finally {
        $secret.Dispose()
    }
}
Save-CmmcConnection dev cmmcDB_DEV
Save-CmmcConnection homo cmmcDB_HOMO
Save-CmmcConnection main cmmcDB
