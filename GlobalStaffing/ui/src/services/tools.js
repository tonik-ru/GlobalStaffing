const screen = window.matchMedia("only screen and (max-width: 760px)").matches;

const isMobile = screen && ('ontouchstart' in document.documentElement && navigator.userAgent.match(/Mobi/));

export { isMobile };