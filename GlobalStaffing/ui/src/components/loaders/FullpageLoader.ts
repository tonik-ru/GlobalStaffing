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
				loaderElement.classList.remove('db-i');
				loaders -= 1;
				if (loaders < 0) loaders = 0;
			}
		}
		console.log(loaders);
	}, 100);
}
