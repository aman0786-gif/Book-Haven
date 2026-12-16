using Microsoft.Extensions.Configuration;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace Ecommerce_Book_Project.Utilities
{
    public interface ITwilioService
    {
        Task SendOrderSmsAsync(
            string toPhone,
            string customerName,
            int orderId,
            double orderTotal);

        Task MakeOrderCallAsync(
            string toPhone,
            string customerName,
            int orderId);
    }

    public class TwilioService : ITwilioService
    {
        private readonly IConfiguration _config;

        public TwilioService(IConfiguration config)
        {
            _config = config;
        }

        private void InitializeTwilio()
        {
            var accountSid = _config["Twilio:AccountSid"];
            var authToken = _config["Twilio:AuthToken"];

            if (string.IsNullOrWhiteSpace(accountSid))
                throw new Exception("Twilio AccountSid is missing.");

            if (string.IsNullOrWhiteSpace(authToken))
                throw new Exception("Twilio AuthToken is missing.");

            TwilioClient.Init(accountSid, authToken);
        }


        // ============================================================
        // SMS
        // ============================================================
        public async Task SendOrderSmsAsync(
            string toPhone,
            string customerName,
            int orderId,
            double orderTotal)
        {
            InitializeTwilio();

            var fromNumber = _config["Twilio:FromNumber"];

            if (string.IsNullOrWhiteSpace(fromNumber))
                throw new Exception("Twilio FromNumber is missing.");

            if (string.IsNullOrWhiteSpace(toPhone))
                throw new Exception("Customer phone number is missing.");

            // IMPORTANT:
            // Twilio Trial accounts only allow their predefined
            // trial SMS content.
            var message =
                "Sent from your Twilio trial account";

            var result = await MessageResource.CreateAsync(
                body: message,
                from: new PhoneNumber(fromNumber),
                to: new PhoneNumber(toPhone)
            );

            Console.WriteLine(
                "SMS SENT SUCCESSFULLY"
            );

            Console.WriteLine(
                "SMS SID: " + result.Sid
            );
        }


        // ============================================================
        // PHONE CALL
        // ============================================================
        public async Task MakeOrderCallAsync(
            string toPhone,
            string customerName,
            int orderId)
        {
            InitializeTwilio();

            var fromNumber = _config["Twilio:FromNumber"];

            if (string.IsNullOrWhiteSpace(fromNumber))
                throw new Exception("Twilio FromNumber is missing.");

            if (string.IsNullOrWhiteSpace(toPhone))
                throw new Exception("Customer phone number is missing.");

            var safeName =
                System.Security.SecurityElement.Escape(
                    customerName ?? "Customer"
                );

            var twiml =
                "<Response>" +
                "<Say voice=\"alice\">" +
                $"Hello {safeName}. " +
                $"Your order number {orderId} has been placed successfully. " +
                "Thank you for shopping with us. " +
                "Your order is now being processed. " +
                "Have a great day!" +
                "</Say>" +
                "</Response>";

            var call = await CallResource.CreateAsync(
                twiml: new Twilio.Types.Twiml(twiml),
                from: new PhoneNumber(fromNumber),
                to: new PhoneNumber(toPhone)
            );

            Console.WriteLine(
                "CALL CREATED SUCCESSFULLY"
            );

            Console.WriteLine(
                "CALL SID: " + call.Sid
            );
        }
    }
}
