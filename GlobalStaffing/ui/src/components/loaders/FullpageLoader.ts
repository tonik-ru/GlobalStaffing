import _ from '../../services/utilities/languages'

let fplTmr;
export default function fullPageLoader(open=true){
    let loaderElement = document.querySelector(".loadingAnimation");
    if (!loaderElement) {
        let le = document.createElement('div');
        le.className = "loadingAnimation";
        le.setAttribute("data-text", _.GetHelp("hDontWorryMinute"))
        document.body.appendChild(le);
        loaderElement = le;
    }

    clearTimeout(fplTmr);
    fplTmr = setTimeout(function() {
        if (loaderElement) {
            if (open) {
                loaderElement.classList.add("db-i");
            } else {
                loaderElement.classList.remove("db-i");
            }
        }
    }, 100);
}