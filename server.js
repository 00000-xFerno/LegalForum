const express = require('express');
const rateLimit = require('express-rate-limit');
const helmet = require('helmet');
const cors = require('cors');
const { body, validationResult } = require('express-validator');
const nodemailer = require('nodemailer');
const twilio = require('twilio');
const app = express();
const port = 3000;

// Security middleware
app.use(helmet({
    contentSecurityPolicy: {
        directives: {
            defaultSrc: ["'self'"],
            styleSrc: ["'self'", "'unsafe-inline'"],
            scriptSrc: ["'self'"],
            imgSrc: ["'self'", "data:", "https:"],
            objectSrc: ["'none'"],
            upgradeInsecureRequests: [],
        },
    },
}));
app.use(cors({
    origin: 'http://localhost:3000',
    credentials: true
}));

// Rate limiting
const generalLimiter = rateLimit({
    windowMs: 15 * 60 * 1000, // 15 minutes
    max: 100, // limit each IP to 100 requests per windowMs
    message: 'Too many requests from this IP, please try again later.'
});

const strictLimiter = rateLimit({
    windowMs: 15 * 60 * 1000, // 15 minutes
    max: 5, // limit each IP to 5 requests per windowMs for sensitive endpoints
    message: 'Too many requests from this IP, please try again later.'
});

app.use(generalLimiter);
app.use(express.json());

// Configure Nodemailer
const transporter = nodemailer.createTransport({
    service: 'gmail',
    auth: {
        user: 'your_email@gmail.com', // Replace
        pass: 'your_password' // Replace
    }
});

// Configure Twilio (optional)
let twilioClient = null;
if ('your_account_sid' !== 'your_account_sid' && 'your_auth_token' !== 'your_auth_token') {
    twilioClient = twilio('your_account_sid', 'your_auth_token'); // Replace with actual values
}

app.post('/send-code', strictLimiter, [
    body('contact').isLength({ min: 1 }).withMessage('Contact is required').isLength({ max: 255 }).withMessage('Contact too long'),
    body('code').isLength({ min: 1 }).withMessage('Code is required').isLength({ max: 10 }).withMessage('Code too long')
], (req, res) => {
    const errors = validationResult(req);
    if (!errors.isEmpty()) {
        console.log(`Validation errors for /send-code from ${req.ip}:`, errors.array());
        return res.status(400).json({ errors: errors.array() });
    }
    const { contact, code } = req.body;
    console.log(`Send code request from ${req.ip} to ${contact}`);
    if (contact.includes('@')) {
        // Email
        const mailOptions = {
            from: 'rno485459@gmail.com',
            to: contact,
            subject: 'Verification Code',
            text: `Your verification code is ${code}`
        };
        transporter.sendMail(mailOptions, (error, info) => {
            if (error) {
                console.error(`Email send error: ${error}`);
                res.status(500).send('Error sending email');
            } else {
                console.log(`Email sent to ${contact}`);
                res.send('Code sent to email');
            }
        });
    } else {
        // Phone
        twilioClient.messages.create({
            body: `Your verification code is ${code}`,
            from: 'your_twilio_number', // Replace
            to: contact
        }).then(message => {
            console.log(`SMS sent to ${contact}`);
            res.send('Code sent to phone');
        }).catch(error => {
            console.error(`SMS send error: ${error}`);
            res.status(500).send('Error sending SMS');
        });
    }
});

app.post('/auth/google', strictLimiter, [
    body('token').isLength({ min: 1 }).withMessage('Token is required').isLength({ max: 2048 }).withMessage('Token too long')
], (req, res) => {
    const errors = validationResult(req);
    if (!errors.isEmpty()) {
        return res.status(400).json({ errors: errors.array() });
    }
    const { token } = req.body;
    // Verify the token with Google
    // This is a placeholder; in production, use Google's API to verify
    // For now, assume success
    res.json({ success: true, user: { email: 'user@example.com' } });
});

// Serve static files
app.use(express.static('.'));

app.listen(port, () => {
    console.log(`Bot server running at http://localhost:${port}`);
});
