namespace Server.EmailTemplates
{
    public static class EmailConfirmationTemplate
    {
        public static string Build(string confirmLink)
        {
            var body = $@"
            {EmailTemplateBase.IconBadge("&#9993;&#xFE0E;")}
            <p class='body-title' style='margin:0 0 8px;font-size:30px;font-weight:800;color:#0d1117;letter-spacing:-0.5px;text-align:center;'>Verify your email</p>
            <p class='body-text' style='margin:0 0 18px;font-size:15px;color:#5f6368;line-height:1.4;text-align:center;'>
              Thanks for signing up! Confirm your email to activate your Abbsium account and keep it secure.
            </p>
            {EmailTemplateBase.Button(confirmLink, "Confirm my email")}
            {EmailTemplateBase.Divider()}
            {EmailTemplateBase.FallbackLink(confirmLink)}
            <p style='margin:16px 0 0;font-size:12.5px;color:#9aa0a6;text-align:center;'>&#9201; This link expires in <strong style='color:#5f6368;'>24 hours</strong>.</p>";

            return EmailTemplateBase.Wrap(body);
        }
    }
}
