head.load({ hammer: "/Scripts/hammer.min.js" }, function () {

    let container = document.body;
    let el_pgWrap = x0(".pageWrap");
    let el_bodyContent = x0("#contentFrame");

    var reqAnimationFrame = (function () {
        return window[Hammer.prefixed(window, "requestAnimationFrame")] || function (callback) {
            setTimeout(callback, 1000 / 60);
        }
    })();


    var isScrolling = false;

    var galleryHammer = new Hammer(el_bodyContent, {
        recognizers: [
            [Hammer.Pan, { direction: Hammer.DIRECTION_HORIZONTAL }]
        ]
    });

    // Making the event listener passive means we don't get any delays between
    // the user scrolling and the browser having checked if it should prevent
    // that event
    window.addEventListener('scroll', function () {
        isScrolling = true;
    }, { passive: true });

    window.addEventListener('touchend', function () {
        isScrolling = false;
    });

    galleryHammer.on('pan', function (event) {
        if (isScrolling) {
            return;
        }

        console.log(event)
        // Normal logic...
    });




















    //function dirProp(direction, hProp, vProp) {
    //    return (direction & Hammer.DIRECTION_HORIZONTAL) ? hProp : vProp
    //}

    //function HammerCarousel(container, direction) {
    //    this.container = container;
    //    this.direction = direction;
    //    this.panes = Array.prototype.slice.call(this.container.children, 0);
    //    this.containerSize = this.container[dirProp(direction, 'offsetWidth', 'offsetHeight')];
    //    this.currentIndex = 1;
    //    this.hammer = new Hammer.Manager(this.container);
    //    this.hammer.add(new Hammer.Pan({ direction: this.direction, threshold: 10 }));
    //    this.hammer.on("panstart panmove panend pancancel", Hammer.bindFn(this.onPan, this));
    //    this.show(this.currentIndex);
    //}

    //HammerCarousel.prototype = {
    //    show: function (showIndex, percent, animate) {
    //        showIndex = Math.max(0, Math.min(showIndex, this.panes.length - 1));
    //        percent = percent || 0;

    //        var className = this.container.className;
    //        if (animate) {
    //            if (className.indexOf('animate') === -1) {
    //                this.container.className += ' animate';
    //            }
    //        } else {
    //            if (className.indexOf('animate') !== -1) {
    //                this.container.className = className.replace('animate', '').trim();
    //            }
    //        }

    //        var paneIndex, pos, translate;
    //        for (paneIndex = 0; paneIndex < this.panes.length; paneIndex++) {
    //            pos = (this.containerSize / 100) * (((paneIndex - showIndex) * 100) + percent);
    //            translate = 'translate3d(' + pos + 'px, 0, 0)';
    //            this.panes[paneIndex].style.transform = translate;
    //            this.panes[paneIndex].style.mozTransform = translate;
    //            this.panes[paneIndex].style.webkitTransform = translate;
    //        }
    //        this.currentIndex = showIndex;
    //    },

    //    onPan: function (ev) {
    //        let panDir = ev.additionalEvent;
    //        console.log(panDir)
    //        if (panDir == "panleft" || panDir == "panright") {
    //            var delta = dirProp(this.direction, ev.deltaX, ev.deltaY),
    //                percent = (100 / this.containerSize) * delta,
    //                animate = false;
    //            if (ev.type == 'panend' || ev.type == 'pancancel') {
    //                if (Math.abs(percent) > 30 && ev.type == 'panend') {
    //                    this.currentIndex += (percent < 0) ? 1 : -1;
    //                }
    //                percent = 0;
    //                animate = true;
    //            }
    //            this.show(this.currentIndex, percent, animate);
    //        }
    //    }
    //};

    //var outer = new HammerCarousel(el_bodyContent, Hammer.DIRECTION_HORIZONTAL);

}); // end head.load hammer