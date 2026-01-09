using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Configuration;
using System.Web.Mvc;

namespace Internship.Helper
{
    public class MailsmsHelper
    {
        public async Task SendEmailAsync(string EmailID, string Body, string sub, string Carbon, string BlindCarbon, string userUniversity)
        {
            var apiKeys = new Dictionary<string, string>
      {
          { "THE ICFAI University, Hyderabad", WebConfigurationManager.AppSettings["IFHEZeptoKey"] },
          { "IUDehradun", WebConfigurationManager.AppSettings["DehradunZeptoKey"] },
          { "IUHimachal", WebConfigurationManager.AppSettings["HimachalZeptoKey"] },
          { "IUJaipur", WebConfigurationManager.AppSettings["JaipurZeptoKey"] },
          { "The ICFAI University, Jharkhand", WebConfigurationManager.AppSettings["JharkhandZeptoKey"] },
          { "IUMeghalaya", WebConfigurationManager.AppSettings["MeghalayaZeptoKey"] },
          { "IUMizoram", WebConfigurationManager.AppSettings["MizoramZeptoKey"] },
          { "IUNagaland", WebConfigurationManager.AppSettings["NagalandZeptoKey"] },
          { "ICFAI University Raipur", WebConfigurationManager.AppSettings["RaipurZeptoKey"] },
          { "IUSikkim", WebConfigurationManager.AppSettings["SikkimZeptoKey"] },
          { "IUTripura", WebConfigurationManager.AppSettings["TripuraZeptoKey"] }
      };

            var fromAddresses = new Dictionary<string, string>
      {
          { "THE ICFAI University, Hyderabad", WebConfigurationManager.AppSettings["IFHEMail"] },
          { "IUDehradun", WebConfigurationManager.AppSettings["DehradunMail"] },
          { "IUHimachal", WebConfigurationManager.AppSettings["HimachalMail"] },
          { "IUJaipur", WebConfigurationManager.AppSettings["JaipurMail"] },
          { "The ICFAI University, Jharkhand", WebConfigurationManager.AppSettings["JharkhandMail"] },
          { "IUMeghalaya", WebConfigurationManager.AppSettings["MeghalayaMail"] },
          { "IUMizoram", WebConfigurationManager.AppSettings["MizoramMail"] },
          { "IUNagaland", WebConfigurationManager.AppSettings["NagalandMail"] },
          { "ICFAI University Raipur", WebConfigurationManager.AppSettings["RaipurMail"] },
          { "IUSikkim", WebConfigurationManager.AppSettings["SikkimMail"] },
          { "IUTripura", WebConfigurationManager.AppSettings["TripuraMail"] }
      };

            string ApiKey = apiKeys.ContainsKey(userUniversity) ? apiKeys[userUniversity] : "";
            string Fromaddress = fromAddresses.ContainsKey(userUniversity) ? fromAddresses[userUniversity] : "";

            System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12;
            var baseAddress = "https://api.zeptomail.in/v1.1/email";

            var http = (HttpWebRequest)WebRequest.Create(new Uri(baseAddress));
            http.Accept = "application/json";
            http.ContentType = "application/json";
            http.Method = "POST";
            http.PreAuthenticate = true;
            http.Headers.Add("Authorization", ApiKey);

            // Create the email structure dynamically
            var emailContent = new
            {
                from = new { address = Fromaddress },
                to = new[]
                {
      new { email_address = new { address = EmailID, name = "" } }
  },
                cc = !string.IsNullOrEmpty(Carbon) ? new[] { new { email_address = new { address = Carbon } } } : null,
                bcc = !string.IsNullOrEmpty(BlindCarbon) ? new[] { new { email_address = new { address = BlindCarbon } } } : null,
                subject = sub,
                htmlbody = Body
            };

            try
            {
                using (var client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Clear();
                    client.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
                    client.DefaultRequestHeaders.Add("Authorization", ApiKey);

                    var json = Newtonsoft.Json.JsonConvert.SerializeObject(emailContent);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

                    HttpResponseMessage response = await client.PostAsync(baseAddress, content);

                    if (!response.IsSuccessStatusCode)
                    {
                        string responseBody = await response.Content.ReadAsStringAsync();
                        throw new Exception($"Email send failed. Status: {response.StatusCode}, Response: {responseBody}");
                    }
                }
            }
            catch (Exception ex)
            {
                // Optionally log the exception or rethrow it
                Console.WriteLine($"Error sending email: {ex.Message}");
                throw;
            }
        }


        //[HttpPost]
        //[ValidateAntiForgeryToken]
        public async Task<bool> RequestOtp(string mobile)
        {
            try
            {
                
                var apiKey = WebConfigurationManager.AppSettings["2factor"];
                var client = new HttpClient();
                var request = new HttpRequestMessage(HttpMethod.Get,
                    $"https://2factor.in/API/V1/{apiKey}/SMS/{mobile}/AUTOGEN3/");

                var response = await client.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                    return false;// Json(new { success = false, message = "Failed to send OTP." });

                var responseContent = await response.Content.ReadAsStringAsync();
                if (responseContent.Contains("\"Status\":\"Success\""))
                {
                    return true;// Json(new { success = true, message = "OTP sent successfully." });
                }

                return false;// Json(new { success = false, message = "Failed to send OTP. Response: " + responseContent });
            }
            catch (Exception ex)
            {
                return false;// Json(new { success = false, message = "Error: " + ex.Message });
            }
        }


        public async Task<bool> Verify(string mobile, string otp)
        {
            //mobile =
            // 2️⃣ Verify OTP with 2Factor API
            var apiKey = WebConfigurationManager.AppSettings["2factor"];
            var requestUrl = $"https://2factor.in/API/V1/{apiKey}/SMS/VERIFY3/{mobile}/{otp}";

            var client = new HttpClient();
            var response = await client.GetAsync(requestUrl);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode || !responseContent.Contains("\"Status\":\"Success\""))
            {
                return false;// Json(new { success = false, message = "Invalid OTP." });
            }
            return true;// Json(new { success = true, message = "OTP verified successfully." });
        }
    }
}