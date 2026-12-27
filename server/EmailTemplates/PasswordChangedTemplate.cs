namespace Server.EmailTemplates
{
    public static class PasswordChangedTemplate
    {
        public static string Build(string userName)
        {
            var body = $@"
            {EmailTemplateBase.IconBadge("&#128274;&#xFE0E;")}
            <p class='body-title' style='margin:0 0 8px;font-size:30px;font-weight:800;color:#0d1117;letter-spacing:-0.5px;text-align:center;'>Password changed</p>
            <p class='body-text' style='margin:0 0 12px;font-size:15px;color:#5f6368;line-height:1.4;text-align:center;'>
              Hello {userName}, your password has been changed successfully.
            </p>
            <p style='margin:0 0 24px;font-size:14px;color:#b91c1c;font-weight:600;text-align:center;line-height:1.4;'>
              &#9888; If you don't recognize this activity, please contact your administrator or our support team right away to secure your account.
            </p>
            {EmailTemplateBase.Divider()}
            <p style='margin:0;font-size:12.5px;color:#9aa0a6;text-align:center;'>For your security, never share your password with anyone.</p>";

            return EmailTemplateBase.Wrap(body, "Abbsium", "Security notification");
        }
    }
}
