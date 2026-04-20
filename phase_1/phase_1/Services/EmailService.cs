using System.Net;
using System.Net.Mail;

public class EmailService
{
    public void SendVerificationEmail(string toEmail, string otpCode)
    {
        var smtpClient = new SmtpClient("smtp.gmail.com")
        {
            Port = 587,
            Credentials = new NetworkCredential("redacted@example.com", "REDACTED_SMTP_APP_PASSWORD"),
            EnableSsl = true,
        };
        var mailMessage = new MailMessage
        {
            From = new MailAddress("redacted@example.com"),
            Subject = "Xác thực tài khoản của bạn",
            Body = $"Chào bạn, mã OTP xác thực tài khoản của bạn là: {otpCode}",
            IsBodyHtml = true,
        };
        mailMessage.To.Add(toEmail);
        smtpClient.Send(mailMessage);
    }
}