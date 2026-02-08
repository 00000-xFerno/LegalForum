// Utility function to escape HTML to prevent XSS
function escapeHtml(text) {
    const div = document.createElement('div');
    div.textContent = text;
    return div.innerHTML;
}

// Validate input: check for length, no special chars for username, etc.
function validateInput(input, type) {
    if (!input || input.trim() === '') return false;
    if (type === 'username') {
        // Allow alphanumeric, underscore, dash, min 3 chars
        return /^[a-zA-Z0-9_-]{3,}$/.test(input);
    }
    if (type === 'password') {
        // Min 8 chars, at least one letter and one number
        return /^(?=.*[A-Za-z])(?=.*\d)[A-Za-z\d@$!%*#?&]{8,}$/.test(input);
    }
    return true;
}

// Secure file upload check
function validateFile(file) {
    const allowedTypes = ['image/jpeg', 'image/png', 'image/gif'];
    const maxSize = 2 * 1024 * 1024; // 2MB
    if (!allowedTypes.includes(file.type)) {
        alert('Invalid file type. Only JPEG, PNG, GIF allowed.');
        return false;
    }
    if (file.size > maxSize) {
        alert('File too large. Max 2MB.');
        return false;
    }
    return true;
}



document.getElementById('send-code').addEventListener('click', function() {
    const email = document.getElementById('email').value.trim();
    if (email) {
        fetch('/send-code', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({ contact: email, code: Math.floor(100000 + Math.random() * 900000).toString() })
        })
        .then(response => response.text())
        .then(data => alert(data))
        .catch(error => alert('Error sending code: ' + error));
    } else {
        alert('Please enter email or phone number.');
    }
});

document.getElementById('login-form').addEventListener('submit', function(event) {
    event.preventDefault();
    const email = document.getElementById('email').value.trim();
    const code = document.getElementById('code').value.trim();
    const username = escapeHtml(document.getElementById('username').value.trim());
    const password = document.getElementById('password').value; // Don't escape password, but validate
    if (email && code && validateInput(username, 'username') && validateInput(password, 'password')) {
        alert('Login successful!'); // Placeholder for actual login logic
    } else {
        alert('Please fill all fields and ensure username/password are valid.');
    }
});

// Google Sign-In callback
function handleGoogleSignIn(response) {
    console.log('Google Sign-In response:', response);
    // Send the token to your server for verification
    fetch('/auth/google', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json'
        },
        body: JSON.stringify({ token: response.credential })
    })
    .then(response => response.json())
    .then(data => {
        if (data.success) {
            alert('Logged in with Google!');
            // Redirect or update UI
        } else {
            alert('Google login failed');
        }
    })
    .catch(error => alert('Error with Google login: ' + error));
}

// Apple Sign-In
document.getElementById('apple-signin').addEventListener('click', function() {
    // For Apple Sign-In, you need to use Apple's JS SDK or redirect to Apple's auth URL
    // This is a placeholder; in production, integrate properly
    window.location.href = 'https://appleid.apple.com/auth/authorize?client_id=YOUR_APPLE_CLIENT_ID&redirect_uri=YOUR_REDIRECT_URI&response_type=code&scope=name%20email&response_mode=form_post';
});


