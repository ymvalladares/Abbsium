namespace Server.EmailTemplates
{
    public static class LoginVerificationTemplate
    {
        public static string Build(string code)
        {
            var body = $@"
            {EmailTemplateBase.IconBadge("&#128274;&#xFE0E;")}
            <p class='body-title' style='margin:0 0 8px;font-size:30px;font-weight:800;color:#0d1117;letter-spacing:-0.5px;text-align:center;'>Verify your login</p>
            <p class='body-text' style='margin:0 0 16px;font-size:15px;color:#5f6368;line-height:1.4;text-align:center;'>
              Use the following 6-digit code to complete your sign-in.
            </p>
            {EmailTemplateBase.CodeBox(code)}
            <p style='margin:0 0 8px;font-size:12.5px;color:#9aa0a6;text-align:center;'>&#9201; This code expires in <strong style='color:#5f6368;'>10 minutes</strong>.</p>
            <p style='margin:16px 0 0;font-size:12.5px;color:#9aa0a6;text-align:center;'>
              If you didn't attempt to sign in, please change your password and enable two-factor authentication.
            </p>";

            return EmailTemplateBase.Wrap(body);
        }
    }
}
