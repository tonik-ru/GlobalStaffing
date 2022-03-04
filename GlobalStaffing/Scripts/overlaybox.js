
/* Universal Function Call to Close the OverlayBox */
function overlayBoxClose(closeAll) {
    // if s2fa box was opened ontop of overlaybox and is visible, close that instead
    let s2fa = false;
    let ob = false;
    let forceCloseAll = closeAll || "";
    let s2fab = $(".s2fa_box");
    if (s2fab && s2fab.is(":visible")) { s2fa = true; }
    if ($(".OverlayBox").is(":visible")) { ob = true; }
    if (s2fa) {
        close2fa(false);
        if (closeAll != true) {
            return false;
        }
    }

    if (typeof settings != "undefined" && $.isFunction(settings.onBeforeClose)) {
        settings.onBeforeClose.call(this);
    }

    let bodyhtml = $('body, html');
    let body = $('body');
    $('.OverlayBoxBG').remove();
    if (typeof settings != "undefined" && $.isFunction(settings.onClose)) {
        settings.onClose.call(this);
    }
    $('.OverlayBoxWrapper').remove();

    if ($('.DiscountNotificationWrap').length > 0) {
        $('.DiscountNotificationWrap').removeClass('floating');
    }

    if (body.hasClass('mobile')) {
        $('.MobileHeader').show();
    }

    $(window).unbind("resize.overlayBoxResizing");
    $(window).unbind("scroll.mobileSleek");
    //$(window).unbind("scroll.mobilescroll");
    $("html").removeClass("oBoxMobile");

    if (typeof overGallerySlider != "undefined") {
        delete overGallerySlider;
        $(window).unbind("resize.overGallerySliderResize");
    }

    if (typeof winScr != "undefined") {
        $(window).scrollTop(winScr);
    }

    catchEnterKey(false);

    localStorage.removeItem('sendAmount');

    setTimeout(function () {
        bodyhtml.removeClass('overlayBoxBlurBG hideScrollBar mobileSleek mobilefull mBodyScroll');
    }, 10);

}

var overlayBox = {
    resize: function () {
        WW = $(window).width();
        WH = $(window).height();

        if (settings.format != "full") {
            if (typeof contentHeight == "undefined") {
                contentHeight = $('.OverlayBox').height();
            }
            $('.OverlayBoxWrapper').css({ "top": (WH / 2) - (contentHeight / 2) + $(window).scrollTop(), "left": (WW / 2) - ($('.OverlayBoxWrapper').width() / 2) });
        } else {
            $('.OverlayBoxWrapper').css({ "top": "0px", "left": "0px" });
        }

        $(window).bind("resize.overlayBoxResizing", function () {
            WW = $(window).width();
            WH = $(window).height();
            $('.OverlayBoxBG').width(WW).height(WH).show();
            //if (!isMobile) {
            //    overlayBox.setsize();
            //}
            overlayBox.setsize();
        });

        catchEnterKey(true);

    },
    setup: function (options) {
        let s2fa = false;
        let ob = false;
        let s2fab = $(".s2fa_box");
        if (s2fab && s2fab.is(":visible")) { s2fa = true; }
        if ($(".OverlayBox").is(":visible")) { ob = true; }
        //let curSettings = "";
        //if (ob && !s2fa) { curSettings = settings }
        /* check if overlaybox is already open and visible, and prefer to use s2fa popup instead to avoid closing the first overlaybox, instead hide it only and can be called back after second popup close */
        if (ob && !s2fa) {
            obset = options;
                // pass keepOpen: true to keep original popup overlaybox open and open a secondary one using show2fapopup substitute
            if (typeof obset.keepOpen != "undefined") {
                show2faPopup.setup({ obset });
                delete obset;
                return false;
            }
        }

        // Establish default settings
        settings = $.extend({
            content: null,
            title: null,
            titleOutside: false,
            width: 800,
            height: null,
            padding: 0,
            CSSBG: false,
            customclass: "",
            modal: false,
            resize: false,
            loading: false,
            resizeType: "fixed",
            showOverlay: true,
            onClose: null,
            onBeforeClose: null,
            onOpen: null,
            format: "popup",
            renderInForm: false,
            backgroundBlur: false,
            mobileSleek: false,
            hideX: false
        }, options);


        /* remember window scroll position */
        winScr = $(window).scrollTop();

        let bodyhtml = $('body, html');

        //bodyhtml.addClass('hideScrollBar');

        if (settings.backgroundBlur) {
            bodyhtml.addClass('overlayBoxBlurBG');
        } else {
            bodyhtml.removeClass('overlayBoxBlurBG');
        }

        /* disable mobile sleek if full screen format mode*/
        /* mobile sleek with full breaks scroll, full screen needs ob's scroll */
        if (settings.format == "full") {
            settings.mobileSleek = false;
        }

        if (settings.mobileSleek == true) {
            bodyhtml.addClass('mobileSleek');
        } else {
            bodyhtml.removeClass('mobileSleek');
        }
        if (settings.format == "mobilefull" && isMobile) {
            bodyhtml.addClass('mobilefull');
        } else {
            bodyhtml.removeClass('mobilefull');

        }

        overlayBox.resize();
        var overlayCurrenlyOpen = false;
        if ($('.OverlayBoxBG').length > 0) {
            $('.OverlayBoxBG').remove();
            $('.OverlayBoxWrapper').remove();
            bodyhtml.removeClass('overlayBoxBlurBG');
            overlayCurrenlyOpen = true;
        }

        if (settings.showOverlay) {
            overlay = "<div class='OverlayBoxBG' style='display:none;'></div>";
        } else if (settings.format === "full") {
            overlay = "<div class='OverlayBoxBG' style='display:none!important;'></div>";
        } else {
            overlay = "<div class='OverlayBoxBG' style='display:none!important;'></div>";
        }

        var title = ""
        if (settings.title != null) {
            if (WW <= 767 && !settings.mobileSleek) {
                title = "<div class='overlayBoxTitle' style='padding:" + settings.padding + "''><span class='h2'>" + settings.title + "</span></div>"
            } else {
                title = "<div class='overlayBoxTitle' style='padding:" + settings.padding + "''><span class='h2' style='margin:0; padding:0;'>" + settings.title + "</span></div>"
            }
        } else {
            title = ""
        }

        if (title == "") {
            var oBoxConst = "<div class='OverlayBox' style='padding:" + settings.padding + "'>" + settings.content + "</div>";
        } else {
            var oBoxConst = "<div class='OverlayBox' style='padding:0 " + settings.padding + " " + settings.padding + " " + settings.padding + "'>" + settings.content + "</div>";
        }

        var closeButton = "";
        if (settings.hideX == true) {
            closeButton = "";
        } else {
            closeButton = "<div class='OverlayBoxClose'><svg class='icon-add-plus r45'><use xlink:href='/ui/public/content/icons/icons.svg#icon-add-plus'></use></svg></div>";
        }
        if (overlayCurrenlyOpen) {
            var openEffect = "";
        } else {
            var openEffect = "animated slideInDownShort";
        }
        if (settings.resizeType != "fixed") {
            overlaybox = "<div class='OverlayBoxWrapper " + openEffect + " GenType'>" +
                title +
                closeButton +
                oBoxConst +
                "</div>";
        } else {
            if (settings.titleOutside) {
                overlaybox = "<div class='OverlayBoxWrapper " + openEffect + " FixedType'>" +
                    title +
                    closeButton +
                    "   <div class='OverlayBoxWrapperInner FixedType'>" +
                    oBoxConst +
                    "   </div>";
                "</div>";
            } else {
                overlaybox = "<div class='OverlayBoxWrapper " + openEffect + " FixedType'>" +
                    "   <div class='OverlayBoxWrapperInner FixedType'>" +
                    title +
                    closeButton +
                    oBoxConst +
                    "   </div>";
                "</div>";
            }
        }

        if (settings.renderInForm == false) {
            //$('body').append(overlay + overlaybox);
            body.insertAdjacentHTML("beforeend", overlay + overlaybox);
        } else {
            //$('#Form').append(overlay + overlaybox);
            document.getElementById("Form").insertAdjacentHTML("beforeend", overlay + overlaybox);
        }

        catchEnterKey(true);
        qTipLoad();
        gsContextMenuClose();
        fancyScroll();
        formatCurrency();
        activeLoad();

        if (settings.format === "full") {
            $('.OverlayBoxWrapper').addClass('full');
        } else {
            $('.OverlayBoxWrapper').removeClass('full');
        }

        $('.OverlayBoxWrapper').removeClass('animated');

        if (settings.customclass != "") {
            $('.OverlayBoxWrapper').addClass(settings.customclass);

        }

        if (settings.showOverlay && settings.format != "full") {
            $('.OverlayBoxBG').width(WW).height(WH).show().animate({
                opacity: 0.6
            }, 100, function () {
                if ($.isFunction(settings.onOpen)) {
                    settings.onOpen.call(this);
                }
                overlayBox.setsize(settings.width);
                $('.OverlayBoxWrapper').css({ "opacity": "1", "transform": "none" });

                if (typeof Blazy != "undefined") {
                    var bLazy = new Blazy({
                        offset: 300
                    });
                }

                if ($('body').hasClass('mobile')) {
                    $('.MobileHeader').hide();
                }

                jQuery.event.trigger('OverlayBoxonOpen');
            });
        } else {
            overlayBox.setsize(settings.width);
            //$('.OverlayBoxWrapper').delay(50).stop().animate({ opacity: 1 }, 100, function () { });
            $('.OverlayBoxWrapper').css({ "opacity": "1", "transform": "none" });
            if (typeof Blazy != "undefined") {
                var bLazy = new Blazy({
                    offset: 300
                });
                if (typeof bLazy != "undefined") {
                    bLazy.revalidate();
                }
            }

            if ($.isFunction(settings.onOpen)) {
                settings.onOpen.call(this);
            }


            if ($('body').hasClass('mobile')) {
                $('.MobileHeader').hide();
            }

            jQuery.event.trigger('OverlayBoxonOpen');
        }

        /* Close OverlayBox */
        $('.OverlayBoxBG,.OverlayBoxClose').click(function () {
            if (settings.modal == true && $(this).hasClass('OverlayBoxBG')) {
                return
            }

            if (typeof settings != "undefined" && $.isFunction(settings.onBeforeClose)) {
                settings.onBeforeClose.call(this);
            }

            if (settings.showOverlay) {
                $('.OverlayBoxBG').stop().fadeOut(200, function () {
                    $('.OverlayBoxBG').remove();
                });
            }

            if (settings.backgroundBlur) {
                bodyhtml.removeClass('overlayBoxBlurBG');
            }

            $('.OverlayBoxWrapper').stop().animate({
                opacity: 0
            }, 200, function () {
                if (typeof settings != "undefined" && $.isFunction(settings.onClose)) {
                    settings.onClose.call(this);
                }
                $('.OverlayBoxWrapper').remove();
            });


            if ($('.DiscountNotificationWrap').length > 0) {
                $('.DiscountNotificationWrap').removeClass('floating');
            }


            if ($('body').hasClass('mobile')) {
                $('.MobileHeader').show();
            }

            $(window).unbind("resize.overlayBoxResizing");
            $(window).unbind("scroll.mobileSleek");
            //$(window).unbind("scroll.mobilescroll");
            $("html").removeClass("oBoxMobile");

            if (typeof overGallerySlider != "undefined") {
                delete overGallerySlider;
                $(window).unbind("resize.overGallerySliderResize");
            }

            if (typeof winScr != "undefined") {
                $(window).scrollTop(winScr);
            }

            catchEnterKey(false);

            localStorage.removeItem('sendAmount');

            setTimeout(function () {
                bodyhtml.removeClass('hideScrollBar mobileSleek mobilefull mBodyScroll');
            }, 300);


        });

        /* Universal Link to Close the Overlaybox */
        $('.CloseOverlayBoxLink').click(function (event) {
            event.preventDefault();
            overlayBoxClose();
        });       

    },
    setsize: function (width) {
        if (settings.height == null) {
            contentHeight = $('.OverlayBoxWrapper').outerHeight(true);
        } else {
            contentHeight = parseInt(settings.height);
        }
        contentWidth = settings.width;
        setWidth = settings.width;

        let bodyhtml = $('body, html');

        let extraTop = 40;
        if (settings.hideX == true) {
            if (isMobile) {
                extraTop = 10;
            } else {
                extraTop = 0;
            }
        } else {
            extraTop = 37;
        }

        /* If OverlayBox is in popup mode, not full screen - format */
        if (settings.format == "popup" || (((settings.format != "mobilefull" && settings.format != "full") && isMobile) || settings.format == "mobilefull" && !isMobile)) {
            /* If Resize is NOT allowed */

            if (settings.resize == false) {
                if (WW < contentWidth || WW < setWidth) {
                    contentWidth = WW - 60;
                    setWidth = WW - 60;
                }

                /* If OverlayBox is smaller than Window and not mobile sleek*/
                if (WW <= 767 && !settings.mobileSleek) {
                    /* if mobile */
                    $("html").addClass("oBoxMobile");
                    $('.OverlayBoxWrapper').css({ "width": "100%", "height": "100%" });
                    $('.OverlayBoxWrapperInner, .OverlayBox').css({ "height": "100%" });
                } else { /* if desktop or MOBILE AND SLEEKMOBILE TRUE*/
                    $("html").removeClass("oBoxMobile");
                    $('.OverlayBoxWrapper').css({ "width": contentWidth, "height": "auto" });

                    if (settings.height == null) {
                        contentHeight = $('.OverlayBoxWrapper').outerHeight(true);
                    } else {
                        contentHeight = parseInt(settings.height);
                    }

                    /* popup smaller than screen */
                    if (WH > (contentHeight + (extraTop * 2))) {
                        $('.OverlayBoxWrapper').width(setWidth);
                        if (settings.height == null) {
                            $('.OverlayBoxWrapper').css({ "position": "fixed", "top": (WH / 2) - (contentHeight / 2), "left": (WW / 2) - (setWidth / 2), "height": "auto" });
                        } else {
                            $('.OverlayBoxWrapper').css({ "position": "fixed", "top": (WH / 2) - (contentHeight / 2), "left": (WW / 2) - (setWidth / 2), "height": contentHeight + "px" });
                            if ($('body').hasClass('mobile')) {
                                $('.OverlayBoxWrapperInner, .OverlayBox').css({ "height": "100%" });
                            } else {
                                $('.OverlayBoxWrapperInner, .OverlayBox').height(contentHeight);
                            }
                        }
                    } else {
                        /* popup bigger than screen */
                        //bodyhtml.removeClass('hideScrollBar ');
                        bodyhtml.addClass("mBodyScroll");
                        setTimeout(function () {
                            $('.OverlayBoxWrapper').width(setWidth);
                            if (settings.height == null) {
                                $('.OverlayBoxWrapper').css({ "position": "absolute", "top": $(window).scrollTop() + extraTop, "left": (WW / 2) - (setWidth / 2), "height": "auto" });
                            } else {
                                $('.OverlayBoxWrapper').css({ "position": "absolute", "top": $(window).scrollTop() + extraTop, "left": (WW / 2) - (setWidth / 2), "height": contentHeight + "px" });
                                //$('.OverlayBoxWrapper').css({ "position": "fixed", "top": (WH / 2) - (contentHeight / 2), "left": (WW / 2) - (setWidth / 2), "height": contentHeight + "px" });
                                if ($('body').hasClass('mobile')) {
                                    $('.OverlayBoxWrapperInner, .OverlayBox').css({ "height": "100%" });
                                } else {
                                    $('.OverlayBoxWrapperInner, .OverlayBox').height(contentHeight);
                                }
                            }
                            if (WW <= 767) {
                                $('.OverlayBoxWrapper').css({ "marginBottom": "40px" });
                            }
                            if (isMobile) {

                            } else {
                                var scrollTop = $(window).scrollTop();
                                $(window).bind("scroll.mobileSleek", function () {
                                    if ($(window).scrollTop() < scrollTop) {
                                        $(window).scrollTop(scrollTop);
                                    }
                                });
                            }
                        }, 10);
                    }
                }
            }
            /* If Resize IS TRUE */
            else {
                if (WW <= 768) {
                    $("html").addClass("oBoxMobile");
                } else {
                    $("html").removeClass("oBoxMobile");
                }
                $('.OverlayBoxWrapper').css({ "position": "fixed" });

                if (settings.height == null) {
                    contentHeight = $('.OverlayBoxWrapper').outerHeight(true);
                } else {
                    contentHeight = parseInt(settings.height);
                }

                /* IF RESIZETYPE is NOT Fixed */
                if (settings.resizeType != "fixed") {
                    /* If content is Image - only one image - specific resize */
                    if ($('.OverlayBox').find('img').length == 1 && $('.OverlayBox').find('div, span, p, table, i, svg, iframe').length <= 0) {
                        setTimeout(function () {
                            natW = $('.OverlayBox').find('img').get(0).naturalWidth;
                            natH = $('.OverlayBox').find('img').get(0).naturalHeight;

                            var maxWidth = Math.ceil(WW - WW * 0.18); // Max width for the image
                            var mxh = Math.ceil(WH - WH * 0.18);    // Max height for the image
                            var ratio = 0;  // Used for aspect ratio
                            var width = $('.OverlayBox').find('img').get(0).naturalWidth;    // Current image width
                            var height = $('.OverlayBox').find('img').get(0).naturalHeight; // Current image height

                            // Check if the current width is larger than the max
                            if (width > maxWidth) {
                                ratio = maxWidth / width;   // get ratio for scaling image
                                $('.OverlayBoxWrapper, .OverlayBox, .OverlayBox img').css("width", maxWidth); // Set new width
                                $('.OverlayBoxWrapper, .OverlayBox, .OverlayBox img').css("height", Math.ceil(height * ratio));  // Scale height based on ratio
                                height = height * ratio;    // Reset height to match scaled image
                                width = width * ratio;    // Reset width to match scaled image
                            }

                            // Check if current height is larger than max
                            if (height > mxh) {
                                ratio = mxh / height; // get ratio for scaling image
                                $('.OverlayBoxWrapper, .OverlayBox, .OverlayBox img').css("height", mxh);   // Set new height
                                $('.OverlayBoxWrapper, .OverlayBox, .OverlayBox img').css("width", Math.ceil(width * ratio));    // Scale width based on ratio
                                width = width * ratio;    // Reset width to match scaled image
                                height = height * ratio;    // Reset height to match scaled image
                            }

                            if (width < maxWidth && height < mxh) {
                                $('.OverlayBoxWrapper, .OverlayBox, .OverlayBox img').css("height", height);
                                $('.OverlayBoxWrapper, .OverlayBox, .OverlayBox img').css("width", width);
                            } else if (width < maxWidth || height < mxh) {
                                $('.OverlayBoxWrapper, .OverlayBox, .OverlayBox img').css("height", height);
                                $('.OverlayBoxWrapper, .OverlayBox, .OverlayBox img').css("width", width);
                            }

                            if (typeof natW == "undefined" || natW == 0 || natW == null) {
                                $('.OverlayBoxWrapper, .OverlayBox, .OverlayBox img').css("height", "800px");
                                $('.OverlayBoxWrapper, .OverlayBox, .OverlayBox img').css("width", "800px");
                            }

                            $('.OverlayBoxWrapper').css({ "top": (WH / 2) - ($('.OverlayBoxWrapper').height() / 2), "left": (WW / 2) - ($('.OverlayBoxWrapper').width() / 2) });
                        }, 250);
                    }
                    /* If content is NOT image only - html, span, text, etc - specific resize */
                    else {
                        if ((contentWidth + 50) < WW) {
                            $('.OverlayBoxWrapper').width(contentWidth);
                            $('.OverlayBoxWrapper').css({ "left": (WW / 2) - (contentWidth / 2) });
                        }
                        if ((contentWidth + 50) >= WW) {
                            $('.OverlayBoxWrapper').width(Math.ceil(WW - (WW * 0.18)));
                            $('.OverlayBoxWrapper').css({ "left": (WW / 2) - ($('.OverlayBoxWrapper').width() / 2) });
                        }
                        /* Check of Height after WIDTH resize */
                        if (settings.height == null) {
                            contentHeight = $('.OverlayBox').height();
                        }
                        $('.OverlayBoxWrapper').css({ "height": contentHeight, "top": (WH / 2) - (contentHeight / 2) });
                    }
                    /* IF RESIZETYPE IS Fixed */
                } else {
                    $('.OverlayBoxWrapper').css({ "height": "auto", "bottom": "5%", "left": "5%", "margin": "0", "right": "5%", "top": "10%", "width": "90%" });
                    $('.OverlayBoxWrapperInner').css({ "width": "100%", "height": "100%", "overflow": "hidden", "overflowY": "auto" });
                }
            }
        }
        /* If OverlayBox is full mode - format */
        else if (settings.format == "full" || (settings.format == "mobilefull" && isMobile)) {
            //bodyhtml.addClass('hideScrollBar');
            $('.OverlayBoxWrapper').css({ "position": "fixed", "top": "0px", "left": "0px", "height": "100%", "width": "100%", "overflow-y": "auto", "overflow-x": "hidden" });
        }
        catchEnterKey(true);

        //$(window).unbind("scroll.mobilescroll");
        //let obw = $(".OverlayBoxWrapper");
        //let obwH = obw.outerHeight();
        //let wind = $(window);
        //$(window).bind("scroll.mobilescroll", function () {
        //    obwH = obw.outerHeight();
        //    let obwpt = obw.offset().top;
        //    let allowTop = wind.scrollTop() - obwpt + extraTop;
        //    let allowBottom = obwpt + obwH + 10;

        //    if (allowTop < 0) {
        //        //wind.scrollTop(obwpt - extraTop);
        //        let a1 = obwpt - extraTop;
        //        window.scroll(0, a1);
        //    } else if ((wind.scrollTop() + WH + 10) > allowBottom) {
        //        //wind.scrollTop(obwpt + (obwH - WH + 17) );
        //        let a2 = obwpt + (obwH - WH + 17);
        //        window.scroll(0, a2);
        //        //console.log(wind.scrollTop() + WH + " and " + allowBottom);
        //    }
        //});

    }
};

function aRelOverlayBox() {
    $("a[rel='overlaybox'], a[rel='shadowbox'], a[rel='lightbox']").click(function (e) {
        e.preventDefault();

        if (typeof $(this).attr("data-gallery") != "undefined") {

            var co = $(this).index();
            var g = $(this).parent();
            var dgal = $(this).attr("data-gallery");
            var dataGallery = '<div class="swiper-container overlayBoxGallery"><div class="swiper-wrapper">';

            var galCnt = $("*[data-gallery='" + dgal + "']:visible");

            for (var i = 0; i < galCnt.length; i++) {
                dataGallery += '<div class="swiper-slide"><img src="' + $(galCnt[i]).attr("href") + '" /></div>';
            }

            var productN = "<h3>Customer Images by</h3>" + "<h1>" + $(this).closest(".rvwGrp").find(".rvwAut").text().split("by ")[1].split(" on")[0] + "</h1>";

            dataGallery += '</div>' +
                '<div class="swiper-button-prev sgalleryPrev"></div>' +
                '<div class="swiper-button-next sgalleryNext"></div>' +
                '</div>' +
                '<div class="sGalleryPagWrapper">' +
                '   <div class="sGalleryTitle">' + productN + '</div>' +
                '   <div class="swiper-pagination sgalleryPag"></div>' +
                '   <div class="d-grid gap-2"><a href="javascript:void(0)" class="CloseOverlayBoxLink btn btn-primary btn-sm">Close the Gallery</a></div>' +
                '</div>';

            overlayBox.setup({
                content: dataGallery,
                resize: true,
                resizeType: "fixed",
                customclass: "sGalSL",
                onOpen: function () { renderOverGallerySlider(co, g); }
            });

        } else {
            var ww = $(window).width();
            var con = $(this).attr("href");

            var newImg = new Image();
            newImg.src = con;
            $(newImg).load(function () {
                if (ww < $(newImg).get(0).naturalWidth) {
                    var conW = Math.ceil(ww - ww * 0.18);
                } else {
                    var conW = Math.ceil($(newImg).get(0).naturalWidth);
                }
                var img = "<img src='" + con + "' />"
                overlayBox.setup({
                    content: img,
                    width: conW,
                    padding: "0px",
                    format: "popup",
                    resize: true,
                    resizeType: "generated"
                });
            });
        }
    });
}
