import Data from './services/utilities/data';
import Storage from './services/utilities/storage';
import _ from './services/utilities/languages';
import { sessionSettings, escrow, menus } from './services/utilities/stores'
import { refreshToken, startSessionExpireCountdown, getToken } from './services/utilities/fetch'
import { clearSession, userLogoff } from './components/Login/services'
import { isProduction } from './services/utilities/general';

let firstLoad = true;
let storage = new Storage();

export const getSessionSettings = async (payload?:Object) => {
	// let prevSet = await new Data().get("sessionSettings");
	// let prevAvailableFunds;
	// await balanceChange.update(value => value = false);
	// if (prevSet && prevSet.availableFunds != undefined) {
	// 	prevAvailableFunds = prevSet.availableFunds;
	// }

	let requestObj: object = payload ? payload : {approvals:true}
	// temporary check if dashboard // once we integrate router replace this logic to check for if dashboard component or something along these lines
	// if (location.pathname.toLowerCase().startsWith("/wallets")) {
	// 	// requestObj = {escrow: true, gasPrices: isProduction, approvals:true }
	// 	requestObj = {approvals:true }
	// }
	let set = await new Data().download("sessionSettings", requestObj);
	
        if (set && set.headerMenu) {
            menus.update(value => value = set.headerMenu);
            storage.set("bbMenus", JSON.stringify(set.headerMenu) )
        }
		// $menus = await data.get('bbMenus');
		// if ($accountInformation.isLoggedIn && (!$menus || ($menus && !$menus['Accounts']))) {
		// 	$menus = await data.download('sessionSettings', { menu: true }, { storageName: 'bbMenus', scope: 'headerMenu' });
		// }
	if (set && set.tokenDt && !set.tokenDt.startsWith("000")) {
		const dateNow = new Date().getTime()
		let tokenDate = null;
		let sidDt = storage.get("sidDt");
		if (sidDt && sidDt != "undefined") {
			tokenDate = new Date(sidDt).getTime();
		} else {
			tokenDate = new Date(set.tokenDt).getTime();
		}
		
		// SESSION EXPIRATION TIMER IF LOGGED IN
		if (set.loginStatus == 200) {
			let resultInMinutes = Math.round((tokenDate - dateNow) / 60000);
			if (resultInMinutes < 3 && resultInMinutes > 0) {
				await refreshToken();
			} else if (resultInMinutes < 0 && !location.pathname.toLowerCase().startsWith("/login")) {
				tokenDate = new Date(set.tokenDt).getTime();
				resultInMinutes = Math.round((tokenDate - dateNow) / 60000);
				if (resultInMinutes < 0) {
					userLogoff(true);
				} else {
					await refreshToken();
				}
			}
		} else {
			if (!location.pathname.toLowerCase().startsWith("/login")) {
				userLogoff(true);
			}
		}

	} else if (set && set.tokenDt && set.tokenDt.startsWith("000")) {
		let sid = storage.get("sid");
		
		if (sid && sid != "undefined") {
			storage.remove("sid");
			storage.deleteCookie("sid");
			userLogoff();
		} else {
			await getToken();
		}
    }
    if (requestObj && requestObj["escrow"]) {
        await escrow.update(value => value = set.escrow)
    }
	await sessionSettings.update(value => value = set);
	return set;
}

export const handleInit = async () => {
	if (!firstLoad) return;

	let settings = await getSessionSettings({approvals:true, menu:true });
	
	if (settings && settings.Message && settings.Message.toLowerCase() == 'session expired') {
		if (!location.pathname.toLowerCase().startsWith("/login")) {
			clearSession();
			location.replace("/login");
		}
	}

	// HANDLE LANGUAGES
	let storeddictDt = storage.get("dictDt") && storage.get("dictDt") != null && storage.get("dictDt") != "undefined" ? storage.get("dictDt") : undefined;
	if (settings && settings.dictDt && storeddictDt && settings.dictDt == storeddictDt) {
		// console.log("dates match")
		await _.LoadLanguage(false);
	} else {
		if (settings && settings.dictDt) {
			storage.set("dictDt", settings.dictDt);
		}
		// console.log("downloading dictionary");
 		await _.LoadLanguage(true);
	}

	if (settings && settings.tokenDt && !settings.tokenDt.startsWith("000") && !location.pathname.toLowerCase().startsWith("/login")) {
		startSessionExpireCountdown(); //will start a countdown of 20 minutes and expire session if met, any api fetch will reset timer unless it's sessionsettings or refreshtoken
	}
	// 30sec REFRESH  AVAILABLE BALANCES // SESSIONSETTINGS AND SID TOKEN REFRESH THAT KEEPS SESSION ALIVE
	let refreshTmr;
	let wait = ms => new Promise(r => setTimeout(r, ms));
	let repeat = 
		(ms, func) => new Promise(
			r => (
				refreshTmr = setInterval(func, ms), 
				wait(ms).then(r)
			)
		);
		
	const startSessionUpdate = () => {
		repeat(30000, () => {
			if (settings && !settings.isLoggedIn) { clearInterval(refreshTmr); return false}
			Promise.all([getSessionSettings()]);
		});
	}

	startSessionUpdate();

	if (document.visibilityState) {
		document.addEventListener('visibilitychange', handleVisibilityChange, false);
	}
    function handleVisibilityChange() {
		if (document.visibilityState == "visible") {
			getSessionSettings();
			startSessionUpdate();
        } else {
            if (isProduction) {
                clearInterval(refreshTmr); 
            }
		}
	}
}

