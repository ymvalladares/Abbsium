namespace Server.EmailTemplates
{
    public static class EmailTemplateBase
    {
        private const string BrandBlue = "#1E42B4";
        private const string LightBg = "#F5F3FF";
        private const string FooterBg = "#F8F9FA";

        public static string Wrap(string bodyContent, string headerTitle = "Abbsium", string headerSubtitle = "Create. Publish. Grow.")
        {
            return $@"
<!DOCTYPE html>
<html>
<head>
  <meta charset='UTF-8'>
  <meta name='viewport' content='width=device-width, initial-scale=1.0'>
  <style>
    @media only screen and (max-width: 600px) {{
      .email-bg {{ background-color: #ffffff !important; padding: 0 !important; }}
      .content-table {{ border-radius: 0 !important; border: none !important; box-shadow: none !important; }}
      .header-logo {{ font-size: 22px !important; }}
      .header-subtitle {{ font-size: 11px !important; }}
      .body-title {{ font-size: 26px !important; }}
      .body-text {{ font-size: 14px !important; }}
      .cta-button {{ font-size: 14px !important; padding: 14px 28px !important; }}
      .footer-social {{ font-size: 16px !important; }}
    }}
  </style>
</head>
<body style='margin:0;padding:0;background-color:#F5F3FF;font-family:DM Sans,Segoe UI,Arial,sans-serif;'>
  <table width='100%' cellpadding='0' cellspacing='0' class='email-bg' style='background-color:#F5F3FF;padding:40px 16px;'>
    <tr>
      <td align='center'>
        <table width='100%' cellpadding='0' cellspacing='0' class='content-table' style='max-width:560px;background:#ffffff;border-radius:20px;overflow:hidden;border:1px solid #e8eaed;box-shadow:0 2px 12px rgba(30,66,180,0.04);'>

          <!-- Header -->
          <tr>
            <td style='padding:24px 40px 20px;text-align:center;border-bottom:1px solid #f1f3f4;'>
              <table cellpadding='0' cellspacing='0' style='margin:0 auto;'>
                <tr>
                  <td style='vertical-align:middle;padding-right:10px;'>
                    <!-- Logo mark -->
                    <table cellpadding='0' cellspacing='0'>
                      <tr>
                        <td style='width:42px;height:42px;background:{BrandBlue};border-radius:10px;text-align:center;vertical-align:middle;'>
                          <svg width='22' height='22' viewBox='0 0 24 24' xmlns='http://www.w3.org/2000/svg' style='vertical-align:middle;display:inline-block;'><text x='12' y='18' text-anchor='middle' fill='#ffffff' font-size='18' font-weight='800' font-family='Arial,sans-serif'>A</text></svg>
                        </td>
                      </tr>
                    </table>
                  </td>
                  <td style='vertical-align:middle;'>
                    <p class='header-logo' style='margin:0;font-size:26px;font-weight:800;color:{BrandBlue};letter-spacing:-0.5px;'>{headerTitle}</p>
                    <p class='header-subtitle' style='margin:2px 0 0;font-size:12px;color:#9aa0a6;font-weight:500;'>{headerSubtitle}</p>
                  </td>
                </tr>
              </table>
            </td>
          </tr>

          <!-- Body -->
          <tr>
            <td style='padding:28px 40px 20px;'>
              {bodyContent}
            </td>
          </tr>

          <!-- Disclaimer -->
          <tr>
            <td style='padding:0 40px 24px;text-align:center;'>
              <p style='margin:0;font-size:12.5px;color:#9aa0a6;line-height:1.4;'>
                If you did not request this, please ignore this email or contact our support team.
              </p>
            </td>
          </tr>

          <!-- Copyright -->
          <tr>
            <td style='padding:20px 40px;text-align:center;'>
              <p style='margin:0 0 8px;font-size:12px;color:#b0bec5;'>&copy; {DateTime.UtcNow.Year} Abbsium. All rights reserved.</p>
              <p style='margin:0;font-size:12px;color:#b0bec5;'>
                <a href='#' style='color:{BrandBlue};text-decoration:none;font-weight:700;'>Terms of Service</a>
                &nbsp;|&nbsp;
                <a href='#' style='color:{BrandBlue};text-decoration:none;font-weight:700;'>Privacy Policy</a>
                &nbsp;|&nbsp;
                <a href='#' style='color:{BrandBlue};text-decoration:none;font-weight:700;'>Help Center</a>
              </p>
            </td>
          </tr>

        </table>
      </td>
    </tr>
  </table>
</body>
</html>";
        }

        // Reusable icon circle at top
        public static string IconBadge(string emoji) => $@"
        <table cellpadding='0' cellspacing='0' width='100%'>
          <tr>
            <td align='center' style='padding-bottom:14px;'>
              <table cellpadding='0' cellspacing='0'>
                <tr>
                  <td style='width:56px;height:56px;background:#F5F3FF;border-radius:50%;text-align:center;vertical-align:middle;'>
                    <span style='display:inline-block;font-size:24px;line-height:56px;'>{emoji}</span>
                  </td>
                </tr>
              </table>
            </td>
          </tr>
        </table>";

        // Reusable button block
        public static string Button(string link, string label) => $@"
        <table cellpadding='0' cellspacing='0' width='100%'>
          <tr>
            <td align='center' style='padding:12px 0 28px;'>
              <a href='{link}'
                 class='cta-button'
                  style='display:inline-block;background:{BrandBlue};color:#ffffff;text-decoration:none;font-size:15px;font-weight:700;padding:14px 32px;border-radius:100px;'>
                {label} &#8594;
              </a>
            </td>
          </tr>
        </table>";

        // Reusable divider
        public static string Divider() => @"
        <table cellpadding='0' cellspacing='0' width='100%' style='margin-bottom:24px;'>
          <tr><td style='border-top:1px solid #f1f3f4;'></td></tr>
        </table>";

        // Reusable fallback link
        public static string FallbackLink(string link) => $@"
        <p style='margin:0 0 8px;font-size:13px;color:#9aa0a6;text-align:center;'>If the button doesn't work, copy and paste this link:</p>
        <p style='margin:0;font-size:12px;color:{BrandBlue};word-break:break-all;text-align:center;'>{link}</p>";

        // Info box (for warnings or important notes)
        public static string InfoBox(string text, string bgColor = "#F0F4FF", string borderColor = "#E0E7FF", string textColor = "#1E42B4") => $@"
        <table cellpadding='0' cellspacing='0' width='100%' style='margin-bottom:16px;'>
          <tr>
            <td style='padding:16px;background:{bgColor};border-radius:12px;border:1px solid {borderColor};'>
              <p style='margin:0;font-size:13px;color:{textColor};line-height:1.4;'>
                {text}
              </p>
            </td>
          </tr>
        </table>";

        // Credentials box
        public static string CredentialsBox(string label1, string value1, string label2, string value2) => $@"
        <table cellpadding='0' cellspacing='0' width='100%' style='margin-bottom:16px;'>
          <tr>
            <td style='padding:20px 24px;background:#F0F4FF;border-radius:12px;border:1px solid #E0E7FF;'>
              <table width='100%' cellpadding='0' cellspacing='0'>
                <tr>
                  <td style='padding-bottom:12px;'>
                    <p style='margin:0;font-size:11px;color:#9aa0a6;text-transform:uppercase;letter-spacing:0.5px;font-weight:600;'>{label1}</p>
                    <p style='margin:4px 0 0;font-size:16px;font-weight:700;color:#0d1117;'>{value1}</p>
                  </td>
                </tr>
                <tr>
                  <td style='border-top:1px solid #E0E7FF;padding-top:12px;'>
                    <p style='margin:0;font-size:11px;color:#9aa0a6;text-transform:uppercase;letter-spacing:0.5px;font-weight:600;'>{label2}</p>
                    <p style='margin:4px 0 0;font-size:16px;font-weight:700;color:{BrandBlue};letter-spacing:1px;'>{value2}</p>
                  </td>
                </tr>
              </table>
            </td>
          </tr>
        </table>";

        // Code display box
        public static string CodeBox(string code) => $@"
        <table cellpadding='0' cellspacing='0' width='100%' style='margin-bottom:28px;'>
          <tr>
            <td align='center'>
              <table cellpadding='0' cellspacing='0'>
                <tr>
                  <td style='background:{BrandBlue};padding:20px 40px;border-radius:16px;text-align:center;'>
                    <p style='margin:0;font-size:34px;font-weight:800;color:#ffffff;letter-spacing:8px;font-family:monospace;'>{code}</p>
                  </td>
                </tr>
              </table>
            </td>
          </tr>
        </table>";
    }
}
