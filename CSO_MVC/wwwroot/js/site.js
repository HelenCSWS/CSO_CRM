// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.


function blockInvalid(e) {
    // Block decimal, 'e', '+'
    if ([".", "e", "E", "+"].includes(e.key)) {
        e.preventDefault();
    }
}

// menu

//nav-link

// $(".nav-link").on("click", function (e) {

//     alert("click me");
//     $(".nav-link").removeClass("active");
//     $(this).addClass("active");
// });