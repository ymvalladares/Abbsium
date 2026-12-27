namespace Server.EmailTemplates;

public static class NewOrderTemplate
{
    public static string Build(
        string userName,
        string userEmail,
        string planName,
        string planMode,
        decimal amount,
        string currency,
        string orderId)
    {
        var body = $@"
            {EmailTemplateBase.IconBadge("&#127881;&#xFE0E;")}
            <p class='body-title' style='margin:0 0 8px;font-size:30px;font-weight:800;color:#0d1117;letter-spacing:-0.5px;text-align:center;'>New order received</p>
            <p class='body-text' style='margin:0 0 16px;font-size:15px;color:#5f6368;line-height:1.4;text-align:center;'>
              A user just completed a payment on Abbsium.
            </p>

            <table cellpadding='0' cellspacing='0' width='100%' style='margin-bottom:16px;'>
              <tr>
                <td style='padding-bottom:12px;border-bottom:1px solid #f1f3f4;'>
                  {Row("User", userEmail)}
                </td>
              </tr>
              <tr>
                <td style='padding:12px 0;border-bottom:1px solid #f1f3f4;'>
                  {Row("Username", userName)}
                </td>
              </tr>
              <tr>
                <td style='padding:12px 0;border-bottom:1px solid #f1f3f4;'>
                  {Row("Plan", planName)}
                </td>
              </tr>
              <tr>
                <td style='padding:12px 0;border-bottom:1px solid #f1f3f4;'>
                  {Row("Type", planMode == "subscription" ? "Monthly Subscription" : "One-time Payment")}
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
                <td style='padding-top:12px;'>
                  {Row("Date", DateTime.UtcNow.ToString("MMMM dd, yyyy — HH:mm UTC"))}
                </td>
              </tr>
            </table>

            <p style='margin:0;font-size:12.5px;color:#9aa0a6;text-align:center;'>
              Log in to your dashboard to see the full order details.
            </p>";

        return EmailTemplateBase.Wrap(body, "Abbsium", "New order notification");
    }

    private static string Row(string label, string value) => $@"
        <tr>
            <td style='padding:6px 0;font-size:13px;color:#9aa0a6;font-family:Arial,sans-serif;width:120px;'>{label}</td>
            <td style='padding:6px 0;font-size:13px;color:#0d1117;font-weight:600;font-family:Arial,sans-serif;text-align:right;'>{value}</td>
        </tr>";
}
