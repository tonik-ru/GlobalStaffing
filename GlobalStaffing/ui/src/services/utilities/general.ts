import { LOCAL_DOMAIN } from './urls';

export const Selectors = {
    bbInput: ".bbInput > input",
    bbDD: ".bbDD > .gsContextMenu",
    bbToggle: ".bbToggle",
    bbToggleGroup: ".bbToggleGroup",
    bbCB: ".bbCB"
    
};

export const device = () => {
    if (window != undefined && window.outerWidth != undefined) {
            let width = window.outerWidth;
            let device = "desktop";
            if (width < 768) {
                device = "mobile";
            } else if (width >= 768 && width < 991) {
                device = "tablet";
            } else if (width >= 992) {
                device = "desktop";
            }

            return device;
        }
}

export const isProduction = process.env.PRODUCTION; // rollup replaces on compile

const screenMobile = window.matchMedia("only screen and (max-width: 760px)").matches;
const screenTablet = window.matchMedia("only screen and (min-width: 768px) and (max-width: 991px)").matches;
const screenDesktop = window.matchMedia('(min-width: 992px)').matches;
const isMobile = screenMobile && ('ontouchstart' in document.documentElement && navigator.userAgent.match(/Mobi/));
const isTablet = screenTablet && ('ontouchstart' in document.documentElement && navigator.userAgent.match(/Mobi/));
const isDesktop = screenDesktop && !navigator.userAgent.match(/Mobi/)
const src = process.env.DEVICE === "mobile" ? LOCAL_DOMAIN + '../../../../ui/src' : '/ui/src';
export { isMobile, isTablet, isDesktop, src };

export function debounce(func, time){
    var time = time || 100; // 100 by default if no param
    var timer;
    return function(event){
        if(timer) clearTimeout(timer);
        timer = setTimeout(func, time, event);
    };
}

export function arraysEqual(a, b) {
  if (a === b) return true;
  if (a == null || b == null) return false;
  if (a.length !== b.length) return false;

  // If you don't care about the order of the elements inside
  // the array, you should sort both arrays here.
  // Please note that calling sort on an array will modify that array.
  // you might want to clone your array first.
    for (var i = 0; i < a.length; ++i) {
        if (JSON.stringify(a[i]) !== JSON.stringify(b[i])) {
            return false;
        }
    }
  return true;
}

let hTmr;
export const hover = el => {
    el.onmouseenter = () => { hTmr = setTimeout(() => { el.classList.add("hover") },80) };
    el.onmouseleave = () => { clearTimeout(hTmr); hTmr = setTimeout(() => { el.classList.remove("hover") },0) };
}