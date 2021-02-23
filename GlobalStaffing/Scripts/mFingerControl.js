head.load({ hammer: "/Scripts/hammer.min.js" }, function () {

    if (!body.classList.contains("altStyle")) {
        function isIos() {
            const userAgent = window.navigator.userAgent.toLowerCase();
            return /iphone|ipad|ipod/.test( userAgent );
        }

        function isInStandaloneMode() {
            return ('standalone' in window.navigator) && (window.navigator.standalone);
        }

        let el_bodyContent = x0("#contentFrame");
        let slideCount = el_bodyContent.children.length;
        var activeSlide = 1;
        var sliderManager = initHammer();
        let bg1 = x0(".bgEl1");


        function initHammer() {
            return new Hammer(el_bodyContent, {
                inputClass: isIos() ? Hammer.TouchMouseInput : null,
                recognizers: [
                    [Hammer.Pan, { 
                        direction: 6, 
                        threshold: 25,
                        velocity: 0.3
                    }]
                ]
            });
        }

        if (isIos() && !isInStandaloneMode()) {
            const deviceHeight = window.screen.height;
            if (document.documentElement.getBoundingClientRect().height !== window.innerHeight) {
                if (deviceHeight < 800) {
                    document.body.classList.add('iphone', 'iphone-sm');
                } else {
                    document.body.classList.add('iphone', 'iphone-lg');
                }
            }
            
            window.addEventListener('resize', function() {
                if (document.documentElement.getBoundingClientRect().height === window.innerHeight) {
                    document.body.classList.remove('iphone');
                } else {
                    document.body.classList.add('iphone');
                }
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
        }, { passive: true });

         var WindowCustomEventsModule = (function () {
             var _scrollEndTimeout = 300;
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

        document.addEventListener('touchend', onTouchEnd, { passive: true });
        
        function onTouchEnd(e) {
            body.classList.remove("dragging");
            // if (e.cancelable) {
            //     if (/android.*mobile/i.test(window.navigator.userAgent)) {
            //         if (!document.fullscreenElement) {
            //             document.documentElement.requestFullscreen();
            //         }
            //     }            
            // }
        }

        sliderManager.on('panend', function (e) {
            body.classList.remove("dragging");
            if (allowSwipe) {
                let velX = Math.abs(e.velocityX);
                //requestAnimationFrame(function (timestamp) {
                //    el_bodyContent.classList.add('animate');
                //});
                requestAnimationFrame(function (timestamp) {
                    if (percentage < -15 || (percentage < -2 && velX > 0.8)) {
                        el_bodyContent.classList.add('animate');
                        goToSlide(activeSlide + 1);
                    } else if (percentage > 15 || (percentage > 2 && velX > 0.8)) {
                        el_bodyContent.classList.add('animate');
                        goToSlide(activeSlide - 1);
                    } else {
                        el_bodyContent.classList.add('animate');
                        goToSlide(activeSlide);
                    }
                });
            } else {
                el_bodyContent.classList.add('animate');
                goToSlide(activeSlide);
            }
            isScrolling = false;
            //assignPtr();
        });  
        
        function setTransformation(transformPercentage) {
            el_bodyContent.style.transform = 'translateX( ' + transformPercentage + '% )';
            el_bodyContent.style.webkitTransform  = 'translateX( ' + transformPercentage + '% )';
        }

        sliderManager.on('pan', function (e) {
            const matrix = getComputedStyle(el_bodyContent).transform.match(/matrix.*\((.+)\)/)[1].split(',');
            if (!allowPanCase(e.additionalEvent)
            || x0('.gsContextMenu.active')
            || x0('.dashAccountsList.reodering')
            || x0('#swTabsMobile_dd')
            || x0('.OverlayBox')
            || isScrolling 
            || (e.eventType != 2 && e.eventType != 4)
            ||(['panright', 'pandown', 'panup'].includes(e.additionalEvent) && activeSlide === 0 && +matrix[4] >= 0) 
            || (['panleft', 'pandown', 'panup'].includes(e.additionalEvent) && activeSlide === slideCount - 1 && +matrix[4] <= -window.innerWidth * (slideCount - 2))
            || (['panleft'].includes(e.additionalEvent) && activeSlide === 0 && e.deltaX > 0)
            || (['panright'].includes(e.additionalEvent) && activeSlide === slideCount - 1 && e.deltaX < 0)
            || (e.type === 'pan' && !e.additionalEvent)
            ) {
                allowSwipe = false;
                return;
            }

            if (isIos() && !isInStandaloneMode() && (Math.abs(e.deltaX) < Math.abs(e.deltaY))) {
                isScrolling = true;
                return;
            }

            //if (typeof window.PullToRefresh == "object") {
            //    window.PullToRefresh.destroyAll();
            //    delete ptr;
            //}

            if (!body.classList.contains("dragging")) {
                body.classList.add("dragging");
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
            const currentSlide = activeSlide;
            el_bodyContent.classList.add('animate');
            let event2 = "";
            if (number < 0) {
                activeSlide = 0;
            } else if (number > slideCount - 1) {
                activeSlide = slideCount - 1;
                //event = new CustomEvent("mPage0");
            } else {
                activeSlide = number;
                //event = new CustomEvent("TEALoaded");
            }
            
            var percentage = -( 100 / slideCount ) * activeSlide;
            var cssText = el_bodyContent.style.cssText.replace(/transform.*?;/, '');
            el_bodyContent.style.cssText = cssText + 'transform: translateX(' + percentage + '%); -webkit-transform: translateX(' + percentage + '%);';
            mPageSwitch(activeSlide, extraTitle, activeSlide !== currentSlide);
            body.classList.remove("dragging");

            requestAnimationFrame(function (timestamp) {
                let event1 = new CustomEvent("mPageSwipe");
                event2 = new CustomEvent("mPage-" + activeSlide);
                document.dispatchEvent(event1);
                document.dispatchEvent(event2);
            });


            //assignPtr();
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

function allowPanCase(ev) {
    let event = ev || "";
    let allow = true;
    let el_pnlMain = x0("#pnlMain");
    let el_pnlExtra = x0("#pnlExtra");

    // SETTINGS PAGE
    if (
        ((el_pnlMain.classList.contains("pg_active") && event == "panleft") 
        && (window.location.pathname.toLowerCase().startsWith("/settings") 
            || window.location.pathname.toLowerCase().startsWith("/users")
            || window.location.pathname.toLowerCase().startsWith("/billing")))
        || (x0(".ptr--ptr") && x0(".ptr--ptr").style.minHeight != "" && x0(".ptr--ptr").style.minHeight.toLowerCase() != "0px")
        ) {
        allow = false;
    }

    return allow;

}
//var el_mainContainer = x0("#ptr--plch");
//var el_triggerElement = x0("#pnlMain > .container");
//head.load({ ptr: "/Scripts/pulltorefresh.js" }, function () {
//    let el_pnlMain = x0("#pnlMain");
//    ptr = PullToRefresh.init({
//        mainElement: el_mainContainer,
//        triggerElement: el_pnlMain,
//        distIgnore: 50,
//        instructionsPullToRefresh: "Pull down to refresh",
//        instructionsReleaseToRefresh: "Release to refresh",
//        instructionsRefreshing: "Refreshing",
//        onRefresh() {
//            window.location.reload();
//        },
//        shouldPullToRefresh: () => el_pnlMain.scrollTop == 0 && el_pnlMain.classList.contains("pg_active")
//    });
//});

//function assignPtr() {
//    console.log("assign")
//    var el_mainContainer = x0("#pnlMain > .container");
//    if (typeof ptr == "undefined") {
//        head.load({ ptr: "/Scripts/pulltorefresh.js" }, function () {
//            let el_pnlMain = x0("#pnlMain");
//            ptr = PullToRefresh.init({
//                mainElement: el_mainContainer,
//                triggerElement: el_mainContainer,
//                //distIgnore: 30,
//                instructionsPullToRefresh: "Pull down to refresh",
//                instructionsReleaseToRefresh: "Release to refresh",
//                instructionsRefreshing: "Refreshing",
//                onInit() {
//                    console.log("test")
//                },
//                onRefresh() {
//                    window.location.reload();
//                },
//                shouldPullToRefresh: () => el_pnlMain.scrollTop == 0 && el_pnlMain.classList.contains("pg_active")
//            });
//        });
//    }
//}
//assignPtr();