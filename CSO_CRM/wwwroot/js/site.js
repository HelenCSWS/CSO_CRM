// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.


function blockInvalid(e) {
    // Block decimal, 'e', '+'
    if ([".", "e", "E", "+"].includes(e.key)) {
        e.preventDefault();
    }
}

// A background request cannot navigate the browser when its login cookie expires.
// Send the whole page to Login when such a request receives an authentication challenge.
(function () {
    function goToLogin(status) {
        if (status === 401 && window.csoLoginUrl) {
            window.location.assign(window.csoLoginUrl);
        }
    }

    const send = XMLHttpRequest.prototype.send;
    XMLHttpRequest.prototype.send = function (...args) {
        this.addEventListener('loadend', () => goToLogin(this.status));
        return send.apply(this, args);
    };

    if (window.fetch) {
        const fetch = window.fetch.bind(window);
        window.fetch = (...args) => fetch(...args).then(response => {
            goToLogin(response.status);
            return response;
        });
    }
})();

// menu

//nav-link

// $(".nav-link").on("click", function (e) {

//     alert("click me");
//     $(".nav-link").removeClass("active");
//     $(this).addClass("active");
// });
