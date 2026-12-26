(function () {
    "use strict";

    function startCountdown(element) {
        var remaining = parseInt(element.getAttribute("data-remaining"), 10);
        if (isNaN(remaining)) {
            return;
        }

        var deadline = Date.now() + remaining * 1000;
        var units = {
            days: element.querySelector('[data-unit="days"]'),
            hours: element.querySelector('[data-unit="hours"]'),
            minutes: element.querySelector('[data-unit="minutes"]'),
            seconds: element.querySelector('[data-unit="seconds"]')
        };

        function render() {
            var left = Math.max(0, Math.round((deadline - Date.now()) / 1000));
            units.days.textContent = Math.floor(left / 86400);
            units.hours.textContent = Math.floor((left % 86400) / 3600);
            units.minutes.textContent = Math.floor((left % 3600) / 60);
            units.seconds.textContent = left % 60;

            if (left === 0) {
                window.clearInterval(timer);
                window.setTimeout(function () {
                    window.location.reload();
                }, 1500);
            }
        }

        var timer = window.setInterval(render, 1000);
        render();
    }

    function setupCopyButtons() {
        document.querySelectorAll("[data-copy-target]").forEach(function (button) {
            button.addEventListener("click", function () {
                var input = document.getElementById(button.getAttribute("data-copy-target"));
                if (!input) {
                    return;
                }

                input.select();
                var done = function () {
                    var original = button.textContent;
                    button.textContent = "Kopyalandı";
                    window.setTimeout(function () {
                        button.textContent = original;
                    }, 1500);
                };

                if (navigator.clipboard && navigator.clipboard.writeText) {
                    navigator.clipboard.writeText(input.value).then(done, function () {
                        document.execCommand("copy");
                        done();
                    });
                } else {
                    document.execCommand("copy");
                    done();
                }
            });
        });
    }

    document.querySelectorAll("[data-remaining]").forEach(startCountdown);
    setupCopyButtons();
})();
