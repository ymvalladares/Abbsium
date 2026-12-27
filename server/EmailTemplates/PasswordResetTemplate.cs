namespace Server.EmailTemplates
{
    public static class PasswordResetTemplate
    {
        public static string Build(string resetLink)
        {
            var body = $@"
            {EmailTemplateBase.IconBadge("&#128274;&#xFE0E;")}
            <p class='body-title' style='margin:0 0 8px;font-size:30px;font-weight:800;color:#0d1117;letter-spacing:-0.5px;text-align:center;'>Reset your password</p>
            <p class='body-text' style='margin:0 0 18px;font-size:15px;color:#5f6368;line-height:1.4;text-align:center;'>
              We received a request to reset your password. Click below to choose a new one. If you didn't request this, no action is needed.
            </p>
            {EmailTemplateBase.Button(resetLink, "Reset my password")}
            {EmailTemplateBase.Divider()}
            {EmailTemplateBase.FallbackLink(resetLink)}
            <p style='margin:16px 0 0;font-size:12.5px;color:#9aa0a6;text-align:center;'>&#9201; This link expires in <strong style='color:#5f6368;'>1 hour</strong>.</p>";

            return EmailTemplateBase.Wrap(body);
        }
    }
}
