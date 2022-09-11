// import _ from '../../services/utilities/languages'

let fplTmr;
export default function fullPageLoader(open = true) {
    var loaderElement:any = document.querySelector(".topPageLoader");
    if (!loaderElement) {
        let le = document.createElement('div');
        le.className = "topPageLoader";
        document.body.appendChild(le);
        loaderElement = le;
    }

    clearTimeout(fplTmr);
    fplTmr = setTimeout(function() {
        if (loaderElement) {
            if (open) {
                loaderElement.style.display = ""
            } else {
                loaderElement.style.display = "none"
            }
        }
    }, 100);
}