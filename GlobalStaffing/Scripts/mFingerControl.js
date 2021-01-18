head.load({ hammer: "/Scripts/hammer.min.js" }, function () {

    if (!body.classList.contains("altStyle")) {

        let el_bodyContent = x0("#contentFrame");
        let slideCount = el_bodyContent.children.length;
        var activeSlide = 1;
        var sliderManager = initHammer();
        let bg1 = x0(".bgEl1");

        function initHammer() {
            return new Hammer( el_bodyContent, {
                recognizers: [
                    [Hammer.Pan, { 
                        direction: 6, 
                        threshold: 25,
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
        el_bodyContent.children[activeSlide].addEventListener('scroll', function () {
            isScrolling = true;
            if ($(document).scrollLeft() > 0) {
                $(document).scrollLeft(0);
            }
            if (activeSlide == 1) {
                //window.pageYOffset
            }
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
                 el_bodyContent.children[activeSlide].addEventListener('scroll', _delayedExec(callback), false);
             };
             return {
                 onScrollEnd: onScrollEnd
             }
         })();
         WindowCustomEventsModule.onScrollEnd(function () {
             isScrolling = false;
         });

        el_bodyContent.children[activeSlide].addEventListener('touchend', function () {
            isScrolling = false;
        });
        
        var percentage;        
        let allowSwipe;
        sliderManager.on('panend', function (e) {
            if (allowSwipe) {
                let velX = Math.abs(e.velocityX);
                //requestAnimationFrame(function (timestamp) {
                //    el_bodyContent.classList.add('animate');
                //});
                body.classList.remove("dragging");
                requestAnimationFrame(function (timestamp) {
                    if (percentage < -15 || (percentage < -2 && velX > 0.9)) {
                        el_bodyContent.classList.add('animate');
                        goToSlide( activeSlide + 1 );
                    } else if (percentage > 15 || (percentage > 2 && velX > 0.9)) {
                        el_bodyContent.classList.add('animate');
                        goToSlide( activeSlide - 1 );
                    } else
                        el_bodyContent.classList.add('animate');
                        goToSlide(activeSlide);
                });
            }
        });  
        
        function setTransformation(transformPercentage) {
            el_bodyContent.style.transform = 'translateX( ' + transformPercentage + '% )';
        }

        sliderManager.on('pan', function( e ) {
            const matrix = getComputedStyle(el_bodyContent).transform.match(/matrix.*\((.+)\)/)[1].split(',');
            if (!body.classList.contains("dragging")) {
                body.classList.add("dragging");
            }
            if (x0('.gsContextMenu.active')
            || x0('.dashAccountsList.reodering')
            || x0('#swTabsMobile_dd')
            || isScrolling 
            || (e.eventType != 2 && e.eventType != 4)
            ||(['panright', 'pandown', 'panup'].includes(e.additionalEvent) && activeSlide === 0 && +matrix[4] >= 0) 
            || (['panleft', 'pandown', 'panup'].includes(e.additionalEvent) && activeSlide === slideCount - 1 && +matrix[4] <= -window.innerWidth * (slideCount - 2))
            || (['panleft'].includes(e.additionalEvent) && activeSlide === 0 && e.deltaX > 0)
            || (['panright'].includes(e.additionalEvent) && activeSlide === slideCount - 1 && e.deltaX < 0)
                /* || (e.type === 'pan' && !e.additionalEvent)*/
            ) {
                allowSwipe = false;
                return;
            }
            allowSwipe = true;
            el_bodyContent.classList.remove('animate');
            percentage = 100 / slideCount * e.deltaX / window.innerWidth;
            var transformPercentage = percentage - 100 / slideCount * activeSlide; // NEW
            (Math.abs(percentage) > 2 && transformPercentage <= 0) && setTransformation(transformPercentage);

            /* animate elements on pan */
            //let dX = Math.abs(percentage) * slideCount;
            //let dXD = dX / 100;
            //let dXP = dX / 10;
            //if (activeSlide == 1) {
            //    if (e.additionalEvent == "panright") {
            //        if (dX > 20 && bg1) {
            //            bg1.style.opacity = 1 - dXD;
            //        } else {
            //            bg1.style.opacity = 1
            //        }
            //    }
            //} else {
            //}

        });
        
        // NEW: function that changes the slide
        goToSlide = function (number, extraTitle) {
            el_bodyContent.classList.add('animate');
            if( number < 0 )
                activeSlide = 0;
            else if( number > slideCount - 1 )
                activeSlide = slideCount - 1
            else
                activeSlide = number;
            
            var percentage = -( 100 / slideCount ) * activeSlide;
            var cssText = el_bodyContent.style.cssText.replace(/transform.*?;/, '');
            el_bodyContent.style.cssText = cssText + 'transform: translateX(' + percentage + '%);';
            mPageSwitch(activeSlide, extraTitle);
            body.classList.remove("dragging");
        };
        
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