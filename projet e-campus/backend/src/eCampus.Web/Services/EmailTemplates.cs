namespace eCampus.Web.Services;

public static class EmailTemplates
{
    public static string Wrap(string title, string preheader, string contentHtml)
    {
        var safeTitle = System.Net.WebUtility.HtmlEncode(title);
        var safePre = System.Net.WebUtility.HtmlEncode(preheader);
        return $@"<!doctype html>
<html lang=""fr"">
<head>
  <meta charset=""utf-8"" />
  <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />
  <title>{safeTitle}</title>
</head>
<body style=""margin:0;padding:0;background:#f6f8fb;font-family:Segoe UI,Arial,sans-serif;color:#111827;"">
  <div style=""display:none;max-height:0;overflow:hidden;opacity:0;"">{safePre}</div>
  <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" style=""background:#f6f8fb;padding:24px 12px;"">
    <tr>
      <td align=""center"">
        <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" style=""max-width:620px;background:#ffffff;border:1px solid #e5e7eb;border-radius:16px;overflow:hidden;"">
          <tr>
            <td style=""background:linear-gradient(180deg,#172554 0%,#1e3a8a 100%);padding:24px 28px;color:#ffffff;"">
              <div style=""font-size:22px;font-weight:700;line-height:1.2;"">
                <span style=""display:inline-block;width:34px;height:34px;line-height:34px;text-align:center;border-radius:10px;background:#4f6df5;color:#fff;font-size:13px;font-weight:700;vertical-align:middle;margin-right:10px;"">EC</span>
                <span style=""vertical-align:middle;"">e-Campus</span>
              </div>
              <div style=""margin-top:14px;font-size:20px;font-weight:700;line-height:1.3;"">{safeTitle}</div>
            </td>
          </tr>
          <tr>
            <td style=""padding:28px;font-size:15px;line-height:1.7;color:#334155;"">
              {contentHtml}
            </td>
          </tr>
          <tr>
            <td style=""padding:18px 28px;border-top:1px solid #e5e7eb;background:#f8fafc;font-size:12px;line-height:1.6;color:#6b7280;"">
              Cet email a été envoyé automatiquement par la plateforme e-Campus.<br/>
              Si vous n'êtes pas concerné, vous pouvez ignorer ce message.
            </td>
          </tr>
        </table>
      </td>
    </tr>
  </table>
</body>
</html>";
    }

    public static string InfoBox(string html) =>
        $@"<div style=""margin:16px 0;padding:14px 16px;background:#f8fafc;border:1px solid #e5e7eb;border-radius:12px;"">{html}</div>";

    public static string Button(string label, string url)
    {
        var safeLabel = System.Net.WebUtility.HtmlEncode(label);
        var safeUrl = System.Net.WebUtility.HtmlEncode(url);
        return $@"<p style=""margin:22px 0 0;""><a href=""{safeUrl}"" style=""display:inline-block;background:#172554;color:#ffffff;text-decoration:none;padding:12px 18px;border-radius:10px;font-weight:600;font-size:14px;"">{safeLabel}</a></p>";
    }
}
