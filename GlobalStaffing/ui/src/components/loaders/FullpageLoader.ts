// import _ from '../../services/utilities/languages'

let fplTmr;
let loaders = 0;
export default function fullPageLoader(open = true) {
	let loaderElement = document.querySelector('.loadingAnimation');
	if (!loaderElement) {
		let le = document.createElement('div');
		le.className = 'loadingAnimation';
		le.setAttribute('data-text', window['dictHelp'] && window['dictHelp'].hdontworryminute ? window['dictHelp'].hdontworryminute : "Don't worry, this may take a minute.");
		document.body.appendChild(le);
		loaderElement = le;
	}

	clearTimeout(fplTmr);
	fplTmr = setTimeout(function () {
		if (loaderElement) {
			if (open) {
				loaders += 1;
				loaderElement.classList.add('db-i');
			} else {
				loaders -= 1;
				if (loaders < 0) loaders = 0;
				loaderElement.classList.remove('db-i');
				// if (loaders <= 0) {
				// }
			}
		}
	}, 100);
}
