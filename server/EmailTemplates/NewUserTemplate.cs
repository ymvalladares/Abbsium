namespace Server.EmailTemplates
{
    public static class NewUserTemplate
    {
        public static string Build(string username, string password)
        {
            var body = $@"
            {EmailTemplateBase.IconBadge("&#128075;&#xFE0E;")}
            <p class='body-title' style='margin:0 0 8px;font-size:30px;font-weight:800;color:#0d1117;letter-spacing:-0.5px;text-align:center;'>Welcome to Abbsium</p>
            <p class='body-text' style='margin:0 0 18px;font-size:15px;color:#5f6368;line-height:1.4;text-align:center;'>
              An administrator has created an account for you. Use the credentials below to log in for the first time.
            </p>

            <table cellpadding='0' cellspacing='0' width='100%' style='margin-bottom:28px;'>
              <tr>
                <td style='padding-bottom:20px;border-bottom:1px solid #f1f3f4;'>
                  <p style='margin:0 0 8px;font-size:10px;color:#9aa0a6;text-transform:uppercase;letter-spacing:1px;font-weight:700;text-align:center;'>Your Username</p>
                  <p style='margin:0;font-size:20px;font-weight:800;color:#0d1117;text-align:center;letter-spacing:-0.3px;'>{username}</p>
                </td>
              </tr>
              <tr>
                <td style='padding-top:20px;'>
                  <p style='margin:0 0 8px;font-size:10px;color:#9aa0a6;text-transform:uppercase;letter-spacing:1px;font-weight:700;text-align:center;'>Temporary Password</p>
                  <p style='margin:0;font-size:20px;font-weight:800;color:#1E42B4;text-align:center;letter-spacing:0.5px;'>{password}</p>
                </td>
              </tr>
            </table>

            <p style='margin:0;font-size:13px;color:#92400E;font-weight:600;text-align:center;line-height:1.4;'>&#9888;&#65039; Please change your password after your first login for security reasons.</p>";

            return EmailTemplateBase.Wrap(body, "Abbsium", "Create. Publish. Grow.");
        }
    }
}
