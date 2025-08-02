import fetch from './fetch';

declare global {
	interface Window {
		dictLabel?: string;
		dictHelp?: string;
		dictError?: string;
	}
}
class TranslationService {
	async initLoad(pull: boolean) {
		const dictLabel = typeof window['dictLabel'] != 'undefined' && window['dictLabel'] != '' ? window['dictLabel'] : '';
		const dictHelp = typeof window['dictHelp'] != 'undefined' && window['dictHelp'] != '' ? window['dictHelp'] : '';
		const dictError = typeof window['dictError'] != 'undefined' && window['dictError'] != '' ? window['dictError'] : '';
		if (!localStorage.getItem('dictLabel') || localStorage.getItem('dictLabel') == 'undefined') pull = true;
		if (!localStorage.getItem('dictHelp') || localStorage.getItem('dictHelp') == 'undefined') pull = true;
		if (!localStorage.getItem('dictError') || localStorage.getItem('dictError') == 'undefined') pull = true;

		if (dictLabel && dictHelp && dictError && !pull) return;

		if (pull) {
			await fetch
				.POST('getDictionary', {}, false, { cache: true, cacheMaxAgeSeconds: 60 * 60 })
				.then((res) => res.json())
				.then((r) => {
					window['dictLabel'] = r['1'];
					window['dictHelp'] = r['2'];
					window['dictError'] = r['3'];
					localStorage.setItem('dictLabel', JSON.stringify(r['1']));
					localStorage.setItem('dictHelp', JSON.stringify(r['2']));
					localStorage.setItem('dictError', JSON.stringify(r['3']));
				});
		} else {
			const dl = localStorage.getItem('dictLabel');
			if (dl) {
				window['dictLabel'] = JSON.parse(dl);
			} else {
				window['dictLabel'] = '';
			}
			const dh = localStorage.getItem('dictHelp');
			if (dh) {
				window['dictHelp'] = JSON.parse(dh);
			} else {
				window['dictHelp'] = '';
			}
			const de = localStorage.getItem('dictError');
			if (de) {
				window['dictError'] = JSON.parse(de);
			} else {
				window['dictError'] = '';
			}
		}

		// if (dictLabel == "" || localStorage.getItem("dictLabel") == null || localStorage.getItem("dictLabel") == "undefined") {
		//     if (pull) {
		//         fetch.POST("getDictionary").then(res => res.json()).then(r => {
		//             window["dictLabel"] = r["1"];
		//             window["dictHelp"] = r["2"];
		//             window["dictError"] = r["3"];
		//             localStorage.setItem("dictLabel", JSON.stringify(r["1"]));
		//             localStorage.setItem("dictHelp",  JSON.stringify(r["2"]));
		//             localStorage.setItem("dictError", JSON.stringify(r["3"]));
		//         });
		//         // const delay = ms => new Promise(res => setTimeout(res, ms));
		//         // await delay(3000);
		//     } else {

		//     }
		// }
	}

	async resolveTranslation(type: any) {
		const getDict = await fetch.POST('getDictionary', { type: type }, false, { cache: true, cacheMaxAgeSeconds: 60 * 60 });
		const getDictResp = await getDict.json();
		return getDictResp;
	}

	GetLabel(key: string) {
		if (!key) return '';
		const dictLabel = window['dictLabel'] ? window['dictLabel'] : '';
		const k = key.toLowerCase();
		if (typeof dictLabel == 'object' && typeof dictLabel[k] != 'undefined') {
			//console.log("from window variable: " + window["dictLabel"][key])
			return dictLabel[k];
		} else {
			return '.';
		}
	}

	GetHelp(key: string) {
		if (!key) return '';
		const dictHelp = window['dictHelp'] ? window['dictHelp'] : '';
		const k = key.toLowerCase();
		if (typeof dictHelp == 'object' && typeof dictHelp[k] != 'undefined') {
			//console.log("from window variable: " + window["dictLabel"][key])
			return dictHelp[k];
		} else {
			return '.';
		}
	}

	GetError(key: string) {
		if (!key) return '';
		const dictError = window['dictError'] ? window['dictError'] : '';
		const k = key.toLowerCase();
		if (typeof dictError == 'object' && typeof dictError[k] != 'undefined') {
			//console.log("from window variable: " + window["dictLabel"][key])
			return dictError[k];
		} else {
			return '.';
		}
	}

	async LoadLanguage(pull: boolean) {
		await this.initLoad(pull);
	}
}

export default new TranslationService();
