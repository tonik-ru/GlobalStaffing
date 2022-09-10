// import _ from '../../services/utilities/languages'

let fplTmr;
export default function fullPageLoader(open = true) {
    var loaderElement = document.querySelector(".topPageLoader");
    if (!loaderElement) {
        let le = document.createElement('div');
        le.className = "topPageLoader";
        document.body.appendChild(le);
        loaderElement = le;
    }

    clearTimeout(fplTmr);
    fplTmr = setTimeout(function() {
        if (loaderElement) {
            console.log(open);
            if (open) {
                loaderElement.classList.add("db-i");
            } else {
                loaderElement.classList.remove("db-i");
            }
        }
    }, 100);
}