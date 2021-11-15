const screen = window.matchMedia("only screen and (max-width: 760px)").matches;

const isMobile = screen && ('ontouchstart' in document.documentElement && navigator.userAgent.match(/Mobi/));
// Have to change this IP for local and for true mobile
const src = isMobile ? 'http://192.168.0.11:45455/' + '../../../../ui/src' : '/ui/src';

export { isMobile, src };