class FetchMini {

	async handleSessionID() {
		let sid;
		let forceGetSid = false;
		const sidDt = localStorage.get('sidDt');
		const dateSid = sidDt && sidDt != 'undefined' ? new Date(sidDt).getTime() : new Date(Date.UTC(0, 0, 0, 0, 0, 0)).getTime();
		const dateNow = new Date().getTime();
		const resultInMinutes = Math.round((dateSid - dateNow) / 60000);
		if (resultInMinutes < 0) forceGetSid = true;

		if (!forceGetSid && localStorage.get('sid')) {
			return;
		} else if (!forceGetSid && localStorage.get('sid')) {
			sid = localStorage.get('sid');
			return;
		} else {
			return await getToken();
		}
	}

	static _config(config: RequestInit = {}) {
		let sid = localStorage.get('sid');
		let lin = '0'; // user logged in

		lin = localStorage.get('lin') //INDOW && WINDOW.sessionSettings && WINDOW.sessionSettings.isLoggedIn ? '1' : '0';
		const headers: HeadersInit = {
			'Content-Type': 'application/json'
		};
		if (sid) {
			headers['sid'] = sid;
			headers['lin'] = lin;
		}

		const _config: RequestInit = {
			// setting default values here
			method: 'POST', // *GET, POST, PUT, DELETE, etc.
			cache: 'no-cache', // *default, no-cache, reload, force-cache, only-if-cached
			credentials: 'same-origin', // include, *same-origin, omit
			headers: headers,
			redirect: 'follow', // manual, *follow, error
			referrerPolicy: 'no-referrer' // no-referrer, *no-referrer-when-downgrade, origin, origin-when-cross-origin, same-origin, strict-origin, strict-origin-when-cross-origin, unsafe-url
			//body: "" // body data type must match "Content-Type" header
		};
		const final = { ..._config, ...config };
		return final;
	}

}