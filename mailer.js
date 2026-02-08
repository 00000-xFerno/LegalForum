import nodemailer from "nodemailer";

const transporter = nodemailer.createTransport({
    service: 'gmail',
    auth: {
        user: 'rno485459@gmail.com',
        pass: 'node.jsactivate.com'
    }
});

export default transporter;
