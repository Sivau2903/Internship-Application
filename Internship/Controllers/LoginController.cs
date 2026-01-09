using Internship.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Web;
using System.Web.Mvc;

namespace Internship.Controllers
{
    public class LoginController : Controller
    {
        private readonly LMSEntities1 _db = new LMSEntities1();
        // GET: Login
        public ActionResult Login()
        {
            return View();
        }

        public ActionResult GenerateCaptcha()
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            var rand = new Random();
            string captchaText = new string(Enumerable.Repeat(chars, 1)
                .Select(s => s[rand.Next(s.Length)]).ToArray());

            Session["Captcha"] = captchaText;

            using (Bitmap bmp = new Bitmap(140, 50))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);


                using (Pen pen = new Pen(Color.Gray, 1))
                {
                    for (int i = 0; i < 8; i++)
                        g.DrawLine(pen, rand.Next(0, bmp.Width), rand.Next(0, bmp.Height),
                            rand.Next(0, bmp.Width), rand.Next(0, bmp.Height));
                }


                using (Font font = new Font("Arial", 22, FontStyle.Bold))
                {
                    for (int i = 0; i < captchaText.Length; i++)
                    {
                        float angle = rand.Next(-20, 20);
                        g.TranslateTransform(20 + i * 20, 20);
                        g.RotateTransform(angle);
                        g.DrawString(captchaText[i].ToString(), font, Brushes.Black, 0, 0);
                        g.ResetTransform();
                    }
                }

                for (int i = 0; i < 50; i++)
                    bmp.SetPixel(rand.Next(bmp.Width), rand.Next(bmp.Height), Color.Gray);

                using (MemoryStream ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Png);
                    return File(ms.ToArray(), "image/png");
                }
            }
        }

        // required constants
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 100_000;

        #region Minimal helpers (paste these)

        private static byte[] TryParseHexString(string hex)
        {
            if (string.IsNullOrWhiteSpace(hex)) return null;
            hex = hex.Trim();
            if (hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) hex = hex.Substring(2);
            hex = new string(hex.Where(c => !char.IsWhiteSpace(c)).ToArray());
            if (hex.Length == 0 || (hex.Length & 1) == 1) return null;
            for (int i = 0; i < hex.Length; i++)
            {
                char c = hex[i];
                bool ok = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!ok) return null;
            }
            var bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                if (!byte.TryParse(hex.Substring(i * 2, 2), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out var b))
                    return null;
                bytes[i] = b;
            }
            return bytes;
        }

        private static bool LooksLikeBase64(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return false;
            s = s.Trim();
            if (s.Length % 4 != 0) return false;
            return System.Text.RegularExpressions.Regex.IsMatch(s, @"^[A-Za-z0-9\+/]*={0,2}$");
        }

        private static string ComputeSha256Hex(string plain)
        {
            if (plain == null) return null;
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var bytes = System.Text.Encoding.UTF8.GetBytes(plain);
                var hash = sha.ComputeHash(bytes);
                var sb = new System.Text.StringBuilder(hash.Length * 2);
                foreach (var b in hash) sb.AppendFormat("{0:x2}", b);
                return sb.ToString();
            }
        }

        public static string HashClientPassword(string clientHashedPasswordHexOrBase64, string saltBase64OrGuid)
        {
            if (string.IsNullOrWhiteSpace(clientHashedPasswordHexOrBase64))
                throw new ArgumentException("Client hashed password is null or empty.", nameof(clientHashedPasswordHexOrBase64));
            if (string.IsNullOrWhiteSpace(saltBase64OrGuid))
                throw new ArgumentException("Salt is null or empty.", nameof(saltBase64OrGuid));

            // parse salt (base64 preferred, fallback to GUID)
            byte[] saltBytes;
            try
            {
                saltBytes = Convert.FromBase64String(saltBase64OrGuid.Trim());
            }
            catch (FormatException)
            {
                if (Guid.TryParse(saltBase64OrGuid.Trim(), out var g))
                    saltBytes = g.ToByteArray();
                else
                    throw new ArgumentException("Salt is not valid Base64 or GUID.", nameof(saltBase64OrGuid));
            }

            // parse client hash: try hex then base64
            byte[] clientHashBytes = TryParseHexString(clientHashedPasswordHexOrBase64);
            if (clientHashBytes == null)
            {
                try
                {
                    clientHashBytes = Convert.FromBase64String(clientHashedPasswordHexOrBase64.Trim());
                }
                catch (FormatException)
                {
                    throw new ArgumentException("Client hashed password is not valid hex or base64.", nameof(clientHashedPasswordHexOrBase64));
                }
            }

            using (var pbkdf2 = new Rfc2898DeriveBytes(clientHashBytes, saltBytes, Iterations, HashAlgorithmName.SHA256))
            {
                var hash = pbkdf2.GetBytes(HashSize);
                return Convert.ToBase64String(hash);
            }
        }

        public static bool VerifyPassword(string enteredClientHexOrBase64OrPlain, string storedHashBase64, string saltBase64OrGuid)
        {
            if (string.IsNullOrWhiteSpace(enteredClientHexOrBase64OrPlain)) return false;
            if (string.IsNullOrWhiteSpace(storedHashBase64)) return false;
            if (string.IsNullOrWhiteSpace(saltBase64OrGuid)) return false;

            // normalize: if input neither hex nor base64, treat as plain and compute SHA256 hex
            string clientValue = enteredClientHexOrBase64OrPlain.Trim();
            if (TryParseHexString(clientValue) == null && !LooksLikeBase64(clientValue))
            {
                clientValue = ComputeSha256Hex(clientValue);
            }

            string computedBase64;
            try
            {
                computedBase64 = HashClientPassword(clientValue, saltBase64OrGuid);
            }
            catch
            {
                return false;
            }

            try
            {
                var a = Convert.FromBase64String(storedHashBase64);
                var b = Convert.FromBase64String(computedBase64);
                if (a.Length != b.Length) return false;
                int diff = 0;
                for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
                return diff == 0;
            }
            catch
            {
                return false;
            }
        }

        #endregion

        #region Minimal Login POST (paste this replacing your existing Login POST)

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.ErrorMessage = "Please provide the required fields.";
                return View(model);
            }

            string captcha = Session["Captcha"]?.ToString();
            if (string.IsNullOrWhiteSpace(model.CaptchaCode) || !string.Equals(model.CaptchaCode.Trim(), captcha, StringComparison.Ordinal))
            {
                ViewBag.ErrorMessage = "Invalid captcha.";
                return View(model);
            }

            var user = _db.tblUsers.FirstOrDefault(u => u.Email == model.Username || u.Username == model.Username);
            if (user == null)
            {
                ViewBag.ErrorMessage = "Email/Username not found.";
                return View(model);
            }

            if (string.IsNullOrEmpty(user.PasswordHash) || string.IsNullOrEmpty(user.PasswordSalt))
            {
                ViewBag.ErrorMessage = "User credentials are invalid.";
                return View(model);
            }

            if (!VerifyPassword(model.Password, user.PasswordHash, user.PasswordSalt))
            {
                ViewBag.ErrorMessage = "Invalid password.";
                return View(model);
            }

            Session["UserID"] = user.UserID;
            Session["UserName"] = user.Email;
            Session["Name"] = user.Username;
            return RedirectToAction("Home", "Admin");
        }

        #endregion


        // -------------------- Logout --------------------
        public ActionResult Logout()
        {
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Login", "Login");
        }

        // Dispose DB context if needed (override Dispose)
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _db?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}