namespace Server.EmailTemplates
{
    public static class AdminPasswordResetTemplate
    {
        public static string Build(string newPassword)
        {
            var body = $@"
            {EmailTemplateBase.IconBadge("&#128273;&#xFE0E;")}
            <p class='body-title' style='margin:0 0 8px;font-size:30px;font-weight:800;color:#0d1117;letter-spacing:-0.5px;text-align:center;'>Password reset</p>
            <p class='body-text' style='margin:0 0 16px;font-size:15px;color:#5f6368;line-height:1.4;text-align:center;'>
              An administrator has reset your password. Use the temporary password below to log in and change it immediately.
            </p>

            <p style='margin:0 0 6px;font-size:11px;color:#9aa0a6;text-transform:uppercase;letter-spacing:0.5px;font-weight:600;text-align:center;'>Temporary Password</p>
            <p style='margin:0 0 24px;font-size:26px;font-weight:800;color:#1E42B4;letter-spacing:2px;text-align:center;'>{newPassword}</p>

            <p style='margin:0;font-size:12.5px;color:#9aa0a6;text-align:center;'>For security reasons, please change your password after logging in.</p>";

            return EmailTemplateBase.Wrap(body);
        }
    }
}
