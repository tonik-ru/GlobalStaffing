head.load({ hammer: "/Scripts/hammer.min.js" }, function () {

    let container = document.body;
    let el_pgWrap = x0(".pageWrap");
    let el_bodyContent = x0("#contentFrame");
    let pageCount = el_bodyContent.children.length;
    let isScrolling = false;
    let percent = 0;
    let animate = false;
    let delta = 0;
    //var reqAnimationFrame = (function () {
    //    return window[Hammer.prefixed(window, "requestAnimationFrame")] || function (callback) {
    //        setTimeout(callback, 1000 / 60);
    //    }
    //})();

    let fingerHammer = new Hammer(el_bodyContent, {
        recognizers: [
            [Hammer.Pan, { direction: Hammer.DIRECTION_HORIZONTAL, threshold:10 }]
        ]
    });

    // Making the event listener passive means we don't get any delays between
    // the user scrolling and the browser having checked if it should prevent that event
    window.addEventListener('scroll', function () {
        isScrolling = true;
    }, { passive: true });

    var WindowCustomEventsModule = (function () {
        var _scrollEndTimeout = 200;
        var _delayedExec = function (callback) {
            var timer;
            return function () {
                timer && clearTimeout(timer);
                timer = setTimeout(callback, _scrollEndTimeout);
            }
        };
        var onScrollEnd = function (callback) {
            window.addEventListener('scroll', _delayedExec(callback), false);
        };
        return {
            onScrollEnd: onScrollEnd
        }
    })();
    WindowCustomEventsModule.onScrollEnd(function () {
        isScrolling = false;
    });

    window.addEventListener('touchend', function () {
        isScrolling = false;
    });

    fingerHammer.on('pan', function (event) {
        if (isScrolling) {
            return;
        } else {
            console.log(event)

            let allowHam = true;

            if (allowHam) {
                let panDir = event.additionalEvent;
                if (panDir == "panleft" || panDir == "panright") {
                    animate = false;
                    delta = event.deltaX
                    percent = 100 / pageCount * delta / container.offsetWidth * pageCount;
                    //let percentageCalculated = percent - 100 / pageCount * 1;

                    el_bodyContent.style.left = percent + "%";


                    //if (event.type == 'panend' || event.type == 'pancancel') {
                    //    if (Math.abs(percent) > 30 && event.type == 'panend') {
                    //        //this.currentIndex += (percent < 0) ? 1 : -1;
                    //    }
                    //    percent = 0;
                    //    animate = true;
                    //}
                }
            }

        }

    });

}); // end head.load hammer