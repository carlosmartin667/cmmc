using System.Net;
using CMMC.Application.Security;

namespace CMMC.Infrastructure.Security;

internal static class IdentityEmailTemplate
{
    public static EmailContent Render(IdentityEmailKind kind, string recipient, Uri origin, string? accountLink)
    {
        var copy = Copy(kind);
        var url = accountLink ?? origin.AbsoluteUri;
        var text = $"""
            CMMC | {copy.Title}

            {copy.Message}

            {copy.CallToAction}
            {url}

            {copy.Footer}

            CMMC · Gestión de accesos
            """;
        var html = $"""
            <!doctype html>
            <html lang="es">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{Safe(copy.Title)} | CMMC</title></head>
            <body style="margin:0;padding:0;background:#f1f5f9;color:#1e293b;font-family:Arial,sans-serif">
            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="background:#f1f5f9">
              <tr><td align="center" style="padding:28px 12px">
              <!--[if mso]><table role="presentation" width="600"><tr><td><![endif]-->
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="max-width:600px;background:#fff;border:1px solid #dbe3ee;border-radius:12px">
                <tr><td style="padding:24px 24px 16px;border-bottom:1px solid #dbe3ee">
                  <strong style="font-size:23px;letter-spacing:1px;color:#144ead">CMMC</strong>
                </td></tr>
                <tr><td style="padding:26px 24px 22px">
                  <h1 style="margin:0 0 16px;font-size:26px;line-height:1.25">{Safe(copy.Title)}</h1>
                  <p style="margin:0 0 22px;font-size:16px;line-height:1.6">{Safe(copy.Message)}</p>
                  <table role="presentation" cellspacing="0" cellpadding="0" border="0"><tr><td bgcolor="#144ead" style="border-radius:6px">
                    <a href="{Safe(url)}" style="display:inline-block;border:12px solid #144ead;border-left-width:18px;border-right-width:18px;color:#fff;font-size:16px;font-weight:bold;text-decoration:none">{Safe(copy.CallToAction)}</a>
                  </td></tr></table>
                  <p style="margin:22px 0 0;color:#475569;font-size:14px;line-height:1.5">{Safe(copy.Footer)}</p>
                </td></tr>
                <tr><td style="padding:18px 24px;border-top:1px solid #dbe3ee;color:#475569;font-size:13px">CMMC · Gestión de accesos</td></tr>
              </table>
              <!--[if mso]></td></tr></table><![endif]-->
              </td></tr>
            </table>
            </body></html>
            """;
        return new(recipient, $"CMMC | {copy.Title}", text, html);
    }

    private static string Safe(string value) => WebUtility.HtmlEncode(value);

    private static TemplateCopy Copy(IdentityEmailKind kind) => kind switch
    {
        IdentityEmailKind.Confirmation => new("Confirmá tu correo", "Estamos verificando tu dirección de correo para habilitarla en CMMC.",
            "Confirmar correo", "El enlace vence en 30 minutos. Si no esperabas una cuenta de CMMC, podés ignorar este mensaje."),
        IdentityEmailKind.Recovery => new("Restablecé tu contraseña", "Recibimos una solicitud para restablecer la contraseña de tu cuenta de CMMC.",
            "Restablecer contraseña", "El enlace vence en 30 minutos. Si no hiciste la solicitud, podés ignorar este mensaje."),
        IdentityEmailKind.Welcome => new("Te damos la bienvenida", "Tu correo quedó confirmado. Ya podés usarlo para ingresar a CMMC y recuperar tu acceso.",
            "Abrir CMMC", "Si necesitás ayuda con tu cuenta, comunicate con tu administrador de CMMC."),
        IdentityEmailKind.PasswordChanged => new("Tu contraseña cambió", "La contraseña de tu cuenta de CMMC se modificó y se revocaron tus sesiones anteriores.",
            "Abrir CMMC", "Si no reconocés el cambio, comunicate con tu administrador de CMMC."),
        IdentityEmailKind.SecurityChanged => new("Cambió la seguridad de tu cuenta", "Se actualizó una configuración de acceso de tu cuenta de CMMC.",
            "Abrir CMMC", "Si no reconocés el cambio, comunicate con tu administrador de CMMC."),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    private sealed record TemplateCopy(string Title, string Message, string CallToAction, string Footer);
}
