#requires -Version 7.2
# Devuelve una credencial DPAPI solo al usuario de Windows que la generó.
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^(superadmin|admin|supervisor|operador|consulta)0[12]$')]
    [string]$UserName,
    [switch]$ShowLocal
)

$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'Se requiere el perfil de Windows de Development.' }
$file = Join-Path $env:LOCALAPPDATA "CMMC/Development/$UserName.dpapi"
if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw 'Credencial local no disponible.' }
$secret = Get-Content -Raw -LiteralPath $file | ConvertTo-SecureString
$credential = [pscredential]::new($UserName, $secret)
if ($ShowLocal) {
    Add-Type -AssemblyName System.Windows.Forms
    $window = [Windows.Forms.Form]::new()
    try {
        $window.Text = "Development · $UserName"
        $window.StartPosition = 'CenterScreen'
        $window.ClientSize = [Drawing.Size]::new(495, 90)
        $window.ShowInTaskbar = $false
        $field = [Windows.Forms.TextBox]::new()
        $field.ReadOnly = $true
        $field.UseSystemPasswordChar = $true
        $field.Dock = 'Top'
        $field.Text = $credential.GetNetworkCredential().Password
        $toggle = [Windows.Forms.CheckBox]::new()
        $toggle.Dock = 'Bottom'
        $toggle.Text = 'Mostrar la clave temporal en esta ventana'
        $toggle.Add_CheckedChanged({ $field.UseSystemPasswordChar = !$toggle.Checked })
        $window.Controls.AddRange(@($field,$toggle))
        $window.Add_Deactivate({ $toggle.Checked = $false })
        [void]$window.ShowDialog()
    } finally {
        $window.Dispose()
        $secret.Dispose()
    }
} else {
    $credential
}
