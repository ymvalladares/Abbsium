namespace Server.EmailTemplates;

public static class OrderConfirmationTemplate
{
    public static string Build(
        string userName,
        string planName,
        string planMode,
        decimal amount,
        string currency,
        string orderId)
    {
        var isSubscription = planMode == "subscription";

        var body = $@"
            {EmailTemplateBase.IconBadge("&#9989;&#xFE0E;")}
            <p class='body-title' style='margin:0 0 8px;font-size:30px;font-weight:800;color:#0d1117;letter-spacing:-0.5px;text-align:center;'>Order confirmed</p>
            <p class='body-text' style='margin:0 0 16px;font-size:15px;color:#5f6368;line-height:1.4;text-align:center;'>
              Hi <strong style='color:#0d1117;'>{userName}</strong>, thank you for your purchase!
              Your <strong style='color:#0d1117;'>{planName}</strong> is now active and ready to use.
            </p>

            <table cellpadding='0' cellspacing='0' width='100%' style='margin-bottom:24px;'>
              <tr>
                <td style='padding-bottom:12px;border-bottom:1px solid #f1f3f4;'>
                  {Row("Plan", planName)}
                </td>
              </tr>
              <tr>
                <td style='padding:12px 0;border-bottom:1px solid #f1f3f4;'>
                  {Row("Type", isSubscription ? "Monthly Subscription" : "One-time Payment")}
                </td>
              </tr>
              <tr>
                <td style='padding:12px 0;border-bottom:1px solid #f1f3f4;'>
                  {Row("Amount", $"{currency} {amount:F2}")}
                </td>
              </tr>
              <tr>
                <td style='padding:12px 0;border-bottom:1px solid #f1f3f4;'>
                  {Row("Order ID", orderId)}
                </td>
              </tr>
              <tr>
                <td style='padding:12px 0;border-bottom:1px solid #f1f3f4;'>
                  {Row("Date", DateTime.UtcNow.ToString("MMMM dd, yyyy"))}
                </td>
              </tr>
              <tr>
                <td style='padding-top:12px;'>
                  {Row("Status", "<span style='color:#1E42B4;font-weight:700;'>Completed</span>")}
                </td>
              </tr>
            </table>

            {(isSubscription ? @"
            <p style='margin:0 0 20px;font-size:13.5px;color:#5f6368;line-height:1.4;text-align:center;'>
              &#128260; Your subscription renews automatically every month.
              You can cancel anytime from your dashboard.
            </p>" : "")}

            {EmailTemplateBase.Button("https://abbsium.com/platform", "Go to Your Dashboard")}

            <p style='margin:0;font-size:12.5px;color:#9aa0a6;line-height:1.4;text-align:center;'>
              If you have any questions about your order, reply to this email or contact us at
              <a href='mailto:yordan.j.martinez@gmail.com' style='color:#1E42B4;'>yordan.j.martinez@gmail.com</a>
            </p>";

        return EmailTemplateBase.Wrap(body, "Abbsium", "Create. Publish. Grow.");
    }

    private static string Row(string label, string value) => $@"
        <tr>
            <td style='padding:6px 0;font-size:13px;color:#9aa0a6;font-family:Arial,sans-serif;width:120px;'>{label}</td>
            <td style='padding:6px 0;font-size:13px;color:#0d1117;font-weight:600;font-family:Arial,sans-serif;text-align:right;'>{value}</td>
        </tr>";
}
