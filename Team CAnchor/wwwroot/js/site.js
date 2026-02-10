// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
// Show/hide password
$('#showPassword').on('change', function () {
    const passwordField = $('#password');
    if ($(this).is(':checked')) {
        passwordField.attr('type', 'text');
    } else {
        passwordField.attr('type', 'password');
    }
});

$('#showConfirmPassword').on('change', function () {
    const confirmField = $('#confirmPassword');
    if ($(this).is(':checked')) {
        confirmField.attr('type', 'text');
    } else {
        confirmField.attr('type', 'password');
    }
});

// Password strength checker
$('#password').on('keyup', function () {
    const password = $(this).val();
    const strength = checkPasswordStrength(password);
    const bar = $('#passwordStrengthBar');
    const text = $('#strengthLevel');

    bar.removeClass('weak fair strong');

    if (password.length === 0) {
        bar.css('width', '0%');
        text.text('-');
    } else if (strength === 'weak') {
        bar.addClass('weak');
        text.text('Weak').css('color', '#dc3545');
    } else if (strength === 'fair') {
        bar.addClass('fair');
        text.text('Fair').css('color', '#ffc107');
    } else if (strength === 'strong') {
        bar.addClass('strong');
        text.text('Strong').css('color', '#28a745');
    }

    // Check password match
    checkPasswordMatch();
});

// Password match checker
$('#confirmPassword').on('keyup', function () {
    checkPasswordMatch();
});

function checkPasswordMatch() {
    const password = $('#password').val();
    const confirmPassword = $('#confirmPassword').val();
    const errorMsg = $('#passwordMatchError');
    const successMsg = $('#passwordMatchSuccess');

    if (confirmPassword.length === 0) {
        errorMsg.hide();
        successMsg.hide();
    } else if (password === confirmPassword) {
        errorMsg.hide();
        successMsg.show();
    } else {
        successMsg.hide();
        errorMsg.show();
    }
}

function checkPasswordStrength(password) {
    let strength = 'weak';

    if (password.length >= 8) {
        strength = 'fair';
    }

    if (password.length >= 12 &&
        /[a-z]/.test(password) &&
        /[A-Z]/.test(password) &&
        /[0-9]/.test(password) &&
        /[^a-zA-Z0-9]/.test(password)) {
        strength = 'strong';
    }

    return strength;
}

// Form submission
$('#registerForm').on('submit', function (e) {
    e.preventDefault();

    const clientName = $('#clientName').val().trim();
    const username = $('#username').val().trim();
    const email = $('#email').val().trim();
    const password = $('#password').val();
    const confirmPassword = $('#confirmPassword').val();
    const agreeTerms = $('#agreeTerms').is(':checked');

    // Validation
    if (!clientName) {
        alert('Please enter your client name');
        return;
    }

    if (username.length < 3 || username.length > 20) {
        alert('Username must be between 3 and 20 characters');
        return;
    }

    if (!email.match(/^[^\s@]+@[^\s@]+\.[^\s@]+$/)) {
        alert('Please enter a valid email address');
        return;
    }

    if (password.length < 8) {
        alert('Password must be at least 8 characters long');
        return;
    }

    if (password !== confirmPassword) {
        alert('Passwords do not match');
        return;
    }

    $(document).ready(function () {
        // Logic to handle the "Reset" button
        $('#resetProfile').click(function () {
            if (confirm("Are you sure you want to reset all changes?")) {
                location.reload();
            }
        });
    });

    $(document).ready(function () {
        // Toggle form visibility
        $('#btnNewRequest').on('click', function () {
            $('#requestFormSection').slideDown();
            $(this).fadeOut();
        });

        $('#cancelRequestBtn').on('click', function () {
            $('#requestFormSection').slideUp();
            $('#btnNewRequest').fadeIn();
            $('#contractRequestForm')[0].reset();
        });
    });

    $(document).ready(function () {
        // Placeholder for search functionality
        $("#contractSearch").on("keyup", function () {
            var value = $(this).val().toLowerCase();
            $("#contractTableBody tr").filter(function () {
                $(this).toggle($(this).text().toLowerCase().indexOf(value) > -1)
            });
        });
    });