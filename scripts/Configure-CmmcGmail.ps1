$ErrorActionPreference = 'Stop'

$project = Join-Path $PSScriptRoot '../backend/cmmcBackend/CMMC.API/CMMC.API.csproj'
if (!(Test-Path -LiteralPath $project -PathType Leaf)) {
    throw 'No se encontró el proyecto CMMC.API.'
}

function Read-EmailAddress([string] $Prompt) {
    $inputAddress = (Read-Host $Prompt).Trim()
    try {
        $address = [System.Net.Mail.MailAddress]::new($inputAddress)
    }
    catch {
        throw 'Ingresá una dirección de correo válida.'
    }
    if ($address.Address -cne $inputAddress) {
        throw 'Ingresá solo la dirección de correo, sin nombre para mostrar.'
    }
    return $address.Address
}

$sender = Read-EmailAddress 'Dirección Gmail autorizada del remitente'
$password = Read-Host 'Contraseña de aplicación de Google' -AsSecureString
try {
    $recipient = Read-EmailAddress 'Dirección destinataria de prueba'
    $value = [System.Net.NetworkCredential]::new('', $password).Password -replace '\s', ''
    if ($value.Length -ne 16) {
        throw 'La contraseña de aplicación de Google debe tener 16 caracteres sin contar espacios.'
    }

    @{
        'Security:Mail:Host' = 'smtp.gmail.com'
        'Security:Mail:Port' = 587
        'Security:Mail:From' = $sender
        'Security:Mail:User' = $sender
        'Security:Mail:Password' = $value
        'Security:Mail:TestRecipient' = $recipient
    } | ConvertTo-Json -Compress | dotnet user-secrets set --project $project 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw 'No se pudo guardar la configuración en User Secrets.'
    }

    Write-Output 'Configuración Gmail guardada en User Secrets de CMMC.API.'
}
finally {
    Remove-Variable value -ErrorAction SilentlyContinue
    $password.Dispose()
}
