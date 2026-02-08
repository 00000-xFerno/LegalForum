using System;
using System.Net;
using System.Net.Mail;
using System.IO;
using System.Text;
using System.Threading;
using System.Linq;

namespace LegalForumBot
{
    /// <summary>
    /// Main program class for the LegalForum verification code bot.
    /// This bot runs a simple HTTP server to handle verification code sending via email.
    /// Supports @gmail.com, @outlook.com/@hotmail.com, @yahoo.com domains.
    /// </summary>
    class Program
    {
        /// <summary>
        /// Entry point of the application.
        /// Starts the HTTP listener and handles incoming requests.
        /// </summary>
        /// <param name="args">Command line arguments (not used).</param>
        static void Main(string[] args)
        {
            // Load configuration from file
            Config config = new Config();
            config.LoadFromFile("config.txt");

            // Initialize logger
            Logger logger = new Logger("bot.log");

            // Initialize sent codes tracker
            SentCodes sentCodes = new SentCodes();

            // Start the HTTP server
            HttpListener listener = new HttpListener();
            listener.Prefixes.Add("http://localhost:8080/");
            listener.Start();

            logger.Log("LegalForum Bot server started on http://localhost:8080/");

            // Main server loop
            while (true)
            {
                try
                {
                    HttpListenerContext context = listener.GetContext();
                    ThreadPool.QueueUserWorkItem(o => HandleRequest(context, config, logger, sentCodes));
                }
                catch (Exception ex)
                {
                    logger.Log("Error in main loop: " + ex.Message);
                }
            }
        }

        /// <summary>
        /// Handles incoming HTTP requests.
        /// Only processes POST requests to /send-code.
        /// </summary>
        /// <param name="context">The HTTP listener context.</param>
        /// <param name="config">Configuration object.</param>
        /// <param name="logger">Logger instance.</param>
        /// <param name="sentCodes">Sent codes tracker.</param>
        static void HandleRequest(HttpListenerContext context, Config config, Logger logger, SentCodes sentCodes)
        {
            string responseString = "";
            try
            {
                if (context.Request.HttpMethod == "POST" && context.Request.Url.AbsolutePath == "/send-code")
                {
                    // Read request body
                    using (StreamReader reader = new StreamReader(context.Request.InputStream, context.Request.ContentEncoding))
                    {
                        string body = reader.ReadToEnd();
                        logger.Log("Received request: " + body);

                        // Parse JSON
                        string contact = ExtractJsonValue(body, "contact");
                        string code = ExtractJsonValue(body, "code");

                        // Validate input
                        if (string.IsNullOrEmpty(contact) || string.IsNullOrEmpty(code))
                        {
                            responseString = "Invalid request data";
                            logger.Log("Invalid request data");
                        }
                        else if (!EmailValidator.IsValidDomain(contact))
                        {
                            responseString = "Unsupported email domain. Only @gmail.com, @outlook.com, @hotmail.com, @yahoo.com supported.";
                            logger.Log("Unsupported domain for: " + contact);
                        }
                        else if (sentCodes.IsRecent(contact))
                        {
                            responseString = "Code already sent recently. Please wait.";
                            logger.Log("Rate limit hit for: " + contact);
                        }
                        else
                        {
                            responseString = SendCode(contact, code, config, logger);
                            if (responseString.Contains("sent to"))
                            {
                                sentCodes.Add(contact, code);
                            }
                        }
                    }
                }
                else
                {
                    context.Response.StatusCode = 404;
                    responseString = "Not Found";
                }
            }
            catch (Exception ex)
            {
                responseString = "Internal Server Error";
                logger.Log("Error handling request: " + ex.Message);
            }

            // Send response
            byte[] buffer = Encoding.UTF8.GetBytes(responseString);
            context.Response.ContentLength64 = buffer.Length;
            context.Response.OutputStream.Write(buffer, 0, buffer.Length);
            context.Response.OutputStream.Close();
        }

        /// <summary>
        /// Sends the verification code via email.
        /// </summary>
        /// <param name="email">Recipient email address.</param>
        /// <param name="code">Verification code.</param>
        /// <param name="config">Configuration object.</param>
        /// <param name="logger">Logger instance.</param>
        /// <returns>Response message.</returns>
        static string SendCode(string email, string code, Config config, Logger logger)
        {
            string smtpServer = EmailValidator.GetSmtpServer(email);
            if (smtpServer == null)
            {
                return "Unsupported email domain";
            }

            try
            {
                using (SmtpClient client = new SmtpClient(smtpServer, config.Port))
                {
                    client.Credentials = new NetworkCredential(config.From, config.Password);
                    client.EnableSsl = true;
                    client.Timeout = 10000; // 10 seconds timeout

                    MailMessage mail = new MailMessage(config.From, email, "LegalForum Verification Code", $"Your verification code is: {code}\n\nThis code expires in 10 minutes.");
                    client.Send(mail);

                    logger.Log("Verification code sent successfully to: " + email);
                    return "Verification code sent to " + email;
                }
            }
            catch (SmtpException smtpEx)
            {
                logger.Log("SMTP error sending to " + email + ": " + smtpEx.Message);
                return "Failed to send code due to SMTP error";
            }
            catch (Exception ex)
            {
                logger.Log("General error sending to " + email + ": " + ex.Message);
                return "Failed to send code";
            }
        }

        /// <summary>
        /// Simple JSON value extractor for "key":"value" pairs.
        /// </summary>
        /// <param name="json">JSON string.</param>
        /// <param name="key">Key to extract.</param>
        /// <returns>Extracted value or empty string.</returns>
        static string ExtractJsonValue(string json, string key)
        {
            string search = "\"" + key + "\":\"";
            int start = json.IndexOf(search);
            if (start == -1) return "";
            start += search.Length;
            int end = json.IndexOf("\"", start);
            if (end == -1) return "";
            return json.Substring(start, end - start);
        }
    }

    /// <summary>
    /// Configuration class to load settings from file.
    /// </summary>
    class Config
    {
        public string SmtpGmail { get; set; } = "smtp.gmail.com";
        public string SmtpOutlook { get; set; } = "smtp-mail.outlook.com";
        public string SmtpYahoo { get; set; } = "smtp.mail.yahoo.com";
        public int Port { get; set; } = 587;
        public string From { get; set; } = "your_email@gmail.com";
        public string Password { get; set; } = "your_app_password";

        /// <summary>
        /// Loads configuration from a text file.
        /// </summary>
        /// <param name="filePath">Path to the config file.</param>
        public void LoadFromFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                Console.WriteLine("Config file not found. Using default settings.");
                return;
            }

            try
            {
                string[] lines = File.ReadAllLines(filePath);
                foreach (string line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;
                    string[] parts = line.Split('=', 2);
                    if (parts.Length == 2)
                    {
                        string key = parts[0].Trim();
                        string value = parts[1].Trim();
                        switch (key.ToLower())
                        {
                            case "smtpgmail":
                                SmtpGmail = value;
                                break;
                            case "smtpoutlook":
                                SmtpOutlook = value;
                                break;
                            case "smtpyahoo":
                                SmtpYahoo = value;
                                break;
                            case "port":
                                if (int.TryParse(value, out int p)) Port = p;
                                break;
                            case "from":
                                From = value;
                                break;
                            case "password":
                                Password = value;
                                break;
                        }
                    }
                }
                Console.WriteLine("Configuration loaded from " + filePath);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error loading config: " + ex.Message);
            }
        }
    }

    /// <summary>
    /// Email validation utilities.
    /// </summary>
    class EmailValidator
    {
        /// <summary>
        /// Checks if the email domain is supported.
        /// </summary>
        /// <param name="email">Email address.</param>
        /// <returns>True if supported.</returns>
        public static bool IsValidDomain(string email)
        {
            return email.EndsWith("@gmail.com") ||
                   email.EndsWith("@outlook.com") ||
                   email.EndsWith("@hotmail.com") ||
                   email.EndsWith("@yahoo.com");
        }

        /// <summary>
        /// Gets the SMTP server for the email domain.
        /// </summary>
        /// <param name="email">Email address.</param>
        /// <returns>SMTP server string or null.</returns>
        public static string GetSmtpServer(string email)
        {
            if (email.EndsWith("@gmail.com")) return "smtp.gmail.com";
            if (email.EndsWith("@outlook.com") || email.EndsWith("@hotmail.com")) return "smtp-mail.outlook.com";
            if (email.EndsWith("@yahoo.com")) return "smtp.mail.yahoo.com";
            return null;
        }
    }

    /// <summary>
    /// Logger class for logging messages to file and console.
    /// </summary>
    class Logger
    {
        private readonly string logFile;

        /// <summary>
        /// Constructor.
        /// </summary>
        /// <param name="file">Log file path.</param>
        public Logger(string file)
        {
            logFile = file;
        }

        /// <summary>
        /// Logs a message with timestamp.
        /// </summary>
        /// <param name="message">Message to log.</param>
        public void Log(string message)
        {
            string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
            try
            {
                File.AppendAllText(logFile, logEntry + Environment.NewLine);
            }
            catch
            {
                // Ignore file write errors
            }
            Console.WriteLine(logEntry);
        }
    }

    /// <summary>
    /// Tracks sent codes to prevent spam and rate limiting.
    /// </summary>
    class SentCodes
    {
        private readonly string file = "sent_codes.txt";

        /// <summary>
        /// Adds a sent code entry.
        /// </summary>
        /// <param name="email">Email address.</param>
        /// <param name="code">Code sent.</param>
        public void Add(string email, string code)
        {
            try
            {
                File.AppendAllText(file, $"{DateTime.Now} - {email} - {code}{Environment.NewLine}");
            }
            catch
            {
                // Ignore
            }
        }

        /// <summary>
        /// Checks if a code was sent to this email recently (within 5 minutes).
        /// </summary>
        /// <param name="email">Email address.</param>
        /// <returns>True if recent.</returns>
        public bool IsRecent(string email)
        {
            if (!File.Exists(file)) return false;
            try
            {
                string[] lines = File.ReadAllLines(file);
                foreach (string line in lines.Reverse().Take(10))
                {
                    string[] parts = line.Split(" - ");
                    if (parts.Length >= 2 && parts[1] == email)
                    {
                        if (DateTime.TryParse(parts[0], out DateTime sent))
                        {
                            if ((DateTime.Now - sent).TotalMinutes < 5) return true;
                        }
                    }
                }
            }
            catch
            {
                // Ignore
            }
            return false;
        }

        /// <summary>
        /// Cleans old entries older than 1 hour.
        /// </summary>
        public void CleanOldEntries()
        {
            if (!File.Exists(file)) return;
            try
            {
                string[] lines = File.ReadAllLines(file);
                var newLines = lines.Where(line =>
                {
                    string[] parts = line.Split(" - ");
                    return parts.Length >= 1 && DateTime.TryParse(parts[0], out DateTime dt) && (DateTime.Now - dt).TotalHours < 1;
                });
                File.WriteAllLines(file, newLines);
            }
            catch
            {
                // Ignore
            }
        }
    }
}
