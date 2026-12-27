namespace Server.EmailTemplates
{
    public static class WelcomeTemplate
    {
        public static string Build(string userName, string dashboardLink)
        {
            var body = $@"
            {EmailTemplateBase.IconBadge("&#127881;&#xFE0E;")}
            <p class='body-title' style='margin:0 0 8px;font-size:30px;font-weight:800;color:#0d1117;letter-spacing:-0.5px;text-align:center;'>Hello {userName}!</p>
            <p class='body-text' style='margin:0 0 18px;font-size:15px;color:#5f6368;line-height:1.4;text-align:center;'>
              Your account is all set. We're excited to have you on board. Head to your dashboard to get started.
            </p>
            {EmailTemplateBase.Button(dashboardLink, "Go to Your Dashboard")}";

            return EmailTemplateBase.Wrap(body, "Abbsium", "Create. Publish. Grow.");
        }
    }
}
