head.load({ hammer: "/Scripts/hammer.min.js" }, function () {

    if (!body.classList.contains("altStyle")) {

        let el_bodyContent = x0("#contentFrame");
        let slideCount = 3;
        var activeSlide = 1;
        var sliderManager = initHammer();
    
        function initHammer() {
            return new Hammer( el_bodyContent, {
                recognizers: [
                    [Hammer.Pan, { 
                        direction: 6, 
                        threshold:20,
                        velocity: 0.3
                    }]
                ]
            });
        }

        let isScrolling = false;

        // sliderManager.add( new Hammer.Pan({ 
        //     direction: Hammer.DIRECTION_ALL, 
        //     threshold: 10, 
        //     pointers: 1, 
        //     velocity: 0.3 }) );
    
        //var reqAnimationFrame = (function () {
        //    return window[Hammer.prefixed(window, "requestAnimationFrame")] || function (callback) {
        //        setTimeout(callback, 1000 / 60);
        //    }
        //})();

        // let fingerHammer = new Hammer(el_bodyContent, {
        //     recognizers: [
        //         [Hammer.Pan, { direction: Hammer.DIRECTION_HORIZONTAL, threshold:10 }]
        //     ]
        // });

        // Making the event listener passive means we don't get any delays between
        // the user scrolling and the browser having checked if it should prevent that event
        window.addEventListener('scroll', function () {
            isScrolling = true;
        }, { passive: true });

         var WindowCustomEventsModule = (function () {
             var _scrollEndTimeout = 400;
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

        sliderManager.on('pan', function( e ) {

            if (x0('.gsContextMenu.active')
            || x0('.dashAccountsList.reodering')
            || x0('#swTabsMobile_dd')
            || isScrolling 
            || (e.eventType != 2 && e.eventType != 4)
            || (e.additionalEvent === 'panright' && activeSlide === 0)
            || (e.additionalEvent === 'panleft' && activeSlide === slideCount - 1)) {
                return;
            }
        
            el_bodyContent.classList.remove('animate');
            var percentage = 100 / slideCount * e.deltaX / window.innerWidth;
            var transformPercentage =  percentage - 100 / slideCount * activeSlide; // NEW
        
            el_bodyContent.style.transform = 'translateX( ' + transformPercentage + '% )';

            if( e.isFinal ) { // NEW: this only runs on event end
                let velX = Math.abs(e.velocityX);
                requestAnimationFrame(function (timestamp) {
                    el_bodyContent.classList.add('animate');
                });
                if (percentage < -15 || (percentage < -3 && velX > 1.2)) {
                    goToSlide( activeSlide + 1 );
                    window.scrollTo(0, 0);
                } else if (percentage > 15 || (percentage > 3 && velX > 1.2)) {
                    goToSlide( activeSlide - 1 );
                    window.scrollTo(0, 0);
                }   else
                    goToSlide(activeSlide);

            }   
          });
      
        // NEW: function that changes the slide
        goToSlide = function( number ) {
            if( number < 0 )
                activeSlide = 0;
            else if( number > slideCount - 1 )
                activeSlide = slideCount - 1
            else
                activeSlide = number;
       
            var percentage = -( 100 / slideCount ) * activeSlide;
            var cssText = el_bodyContent.style.cssText.replace(/transform.*?;/, '');
            el_bodyContent.style.cssText = cssText + 'transform: translateX(' + percentage + '%);';

            // Loading Hamburger Menu
            if (activeSlide == 0) {
                let hamLoc = x0("#pnlHam");  
                if (hamLoc.innerHTML == "") {
                
                    hamLoc.insertAdjacentHTML('beforeend', x0(".hamM").outerHTML);
                }
            }
        };
        
        // let ts;
        // $(window).on('touchstart', function(e) {
        //     const activeMenu = x0('.gsContextMenu.active');
        //     if (activeMenu) {
        //         ts = e.originalEvent.touches[0].clientY;
        //         $(window).on('touchmove', function(e) {
        //             const tm = e.originalEvent.changedTouches[0].clientY;
        //             const menu = activeMenu.querySelector('.gs_cmw');
        //             const menuTop = getComputedStyle(menu).top;
        //             var cssText = menu.style.cssText.replace(/top.*?;/, '');
        //             // menu.style.cssText = cssText + 'top: ' + (parseFloat(menuTop) + (ts - tm)) + 'px !important;';
        //             console.log(parseFloat(menuTop) + (ts - tm));
        //         });
        //     }
        // });

        // fingerHammer.on('pan', function (event) {
        //     if (isScrolling) {
        //         return;
        //     } else {
        //         // console.log(event)

        //         let allowHam = true;

        //         if (allowHam) {
        //             let panDir = event.additionalEvent;
        //             console.log(panDir);
        //             if (panDir == "panleft" || panDir == "panright") {
        //                 animate = false;
        //                 delta = event.deltaX
        //                 percentChange = delta / container.offsetWidth * 100;
        //                 percent += percentChange*.005;
        //                 el_bodyContent.style.left = percent + "%";

        //                 //let percentageCalculated = percent - 100 / pageCount * 1;

                    


        //                 //if (event.type == 'panend' || event.type == 'pancancel') {
        //                 //    if (Math.abs(percent) > 30 && event.type == 'panend') {
        //                 //        //this.currentIndex += (percent < 0) ? 1 : -1;
        //                 //    }
        //                 //    percent = 0;
        //                 //    animate = true;
        //                 //}
        //             }
        //         }

        //     }

        // });


    }


}); // end head.load hammer