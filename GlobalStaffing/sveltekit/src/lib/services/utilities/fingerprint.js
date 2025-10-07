function client() {
	var unknown = '-';

	// screen
	let screenSize = '';
	if (screen.width) {
		let width = screen.width ? screen.width : '';
		let height = screen.height ? screen.height : '';
		screenSize += '' + width + ' x ' + height;
	}

	// browser
	let nVer = navigator.appVersion;
	let nAgt = navigator.userAgent;
	let browser = navigator.appName;
	let version = '' + parseFloat(navigator.appVersion);
	let majorVersion = parseInt(navigator.appVersion, 10);
	let nameOffset, verOffset, ix;

	// Opera
	if ((verOffset = nAgt.indexOf('Opera')) != -1) {
		browser = 'Opera';
		version = nAgt.substring(verOffset + 6);
		if ((verOffset = nAgt.indexOf('Version')) != -1) {
			version = nAgt.substring(verOffset + 8);
		}
	}
	// Opera Next
	if ((verOffset = nAgt.indexOf('OPR')) != -1) {
		browser = 'Opera';
		version = nAgt.substring(verOffset + 4);
	}
	// Edge
	else if ((verOffset = nAgt.indexOf('Edge')) != -1) {
		browser = 'Microsoft Edge';
		version = nAgt.substring(verOffset + 5);
	}
	// MSIE
	else if ((verOffset = nAgt.indexOf('MSIE')) != -1) {
		browser = 'Microsoft Internet Explorer';
		version = nAgt.substring(verOffset + 5);
	}
	// Chrome
	else if ((verOffset = nAgt.indexOf('Chrome')) != -1) {
		browser = 'Chrome';
		version = nAgt.substring(verOffset + 7);
	}
	// Safari
	else if ((verOffset = nAgt.indexOf('Safari')) != -1) {
		browser = 'Safari';
		version = nAgt.substring(verOffset + 7);
		if ((verOffset = nAgt.indexOf('Version')) != -1) {
			version = nAgt.substring(verOffset + 8);
		}
	}
	// Firefox
	else if ((verOffset = nAgt.indexOf('Firefox')) != -1) {
		browser = 'Firefox';
		version = nAgt.substring(verOffset + 8);
	}
	// MSIE 11+
	else if (nAgt.indexOf('Trident/') != -1) {
		browser = 'Microsoft Internet Explorer';
		version = nAgt.substring(nAgt.indexOf('rv:') + 3);
	}
	// Other browsers
	else if ((nameOffset = nAgt.lastIndexOf(' ') + 1) < (verOffset = nAgt.lastIndexOf('/'))) {
		browser = nAgt.substring(nameOffset, verOffset);
		version = nAgt.substring(verOffset + 1);
		if (browser.toLowerCase() == browser.toUpperCase()) {
			browser = navigator.appName;
		}
	}
	// trim the version string
	if ((ix = version.indexOf(';')) != -1) version = version.substring(0, ix);
	if ((ix = version.indexOf(' ')) != -1) version = version.substring(0, ix);
	if ((ix = version.indexOf(')')) != -1) version = version.substring(0, ix);

	majorVersion = parseInt('' + version, 10);
	if (isNaN(majorVersion)) {
		version = '' + parseFloat(navigator.appVersion);
		majorVersion = parseInt(navigator.appVersion, 10);
	}

	// mobile version
	var mobile = /Mobile|mini|Fennec|Android|iP(ad|od|hone)/.test(nVer);

	// cookie
	var cookieEnabled = navigator.cookieEnabled ? true : false;

	if (typeof navigator.cookieEnabled == 'undefined' && !cookieEnabled) {
		document.cookie = 'testcookie';
		cookieEnabled = document.cookie.indexOf('testcookie') != -1 ? true : false;
	}

	// system
	var os = unknown;
	var clientStrings = [
		{ s: 'Windows 10', r: /(Windows 10.0|Windows NT 10.0)/ },
		{ s: 'Windows 8.1', r: /(Windows 8.1|Windows NT 6.3)/ },
		{ s: 'Windows 8', r: /(Windows 8|Windows NT 6.2)/ },
		{ s: 'Windows 7', r: /(Windows 7|Windows NT 6.1)/ },
		{ s: 'Windows Vista', r: /Windows NT 6.0/ },
		{ s: 'Windows Server 2003', r: /Windows NT 5.2/ },
		{ s: 'Windows XP', r: /(Windows NT 5.1|Windows XP)/ },
		{ s: 'Windows 2000', r: /(Windows NT 5.0|Windows 2000)/ },
		{ s: 'Windows ME', r: /(Win 9x 4.90|Windows ME)/ },
		{ s: 'Windows 98', r: /(Windows 98|Win98)/ },
		{ s: 'Windows 95', r: /(Windows 95|Win95|Windows_95)/ },
		{ s: 'Windows NT 4.0', r: /(Windows NT 4.0|WinNT4.0|WinNT|Windows NT)/ },
		{ s: 'Windows CE', r: /Windows CE/ },
		{ s: 'Windows 3.11', r: /Win16/ },
		{ s: 'Android', r: /Android/ },
		{ s: 'Open BSD', r: /OpenBSD/ },
		{ s: 'Sun OS', r: /SunOS/ },
		{ s: 'Linux', r: /(Linux|X11)/ },
		{ s: 'iOS', r: /(iPhone|iPad|iPod)/ },
		{ s: 'Mac OS X', r: /Mac OS X/ },
		{ s: 'Mac OS', r: /(MacPPC|MacIntel|Mac_PowerPC|Macintosh)/ },
		{ s: 'QNX', r: /QNX/ },
		{ s: 'UNIX', r: /UNIX/ },
		{ s: 'BeOS', r: /BeOS/ },
		{ s: 'OS/2', r: /OS\/2/ },
		{ s: 'Search Bot', r: /(nuhk|Googlebot|Yammybot|Openbot|Slurp|MSNBot|Ask Jeeves\/Teoma|ia_archiver)/ }
	];
	for (var id in clientStrings) {
		var cs = clientStrings[id];
		if (cs.r.test(nAgt)) {
			os = cs.s;
			break;
		}
	}

	var osVersion = unknown;
	let regExpExecArray;
	if (/Windows/.test(os)) {
		regExpExecArray = /Windows (.*)/.exec(os);
		if (regExpExecArray) {
			osVersion = regExpExecArray[1];
			os = 'Windows';
		}
	}

	switch (os) {
		case 'Mac OS X':
			regExpExecArray = /Mac OS X ([._\d]+)/.exec(nAgt);
			if (regExpExecArray) osVersion = regExpExecArray[1];
			break;

		case 'Android':
			regExpExecArray = /Android ([._\d]+)/.exec(nAgt);
			if (regExpExecArray) osVersion = regExpExecArray[1];
			break;

		case 'iOS':
			regExpExecArray = /OS (\d+)_(\d+)_?(\d+)?/.exec(nVer);
			if (regExpExecArray) {
				osVersion = regExpExecArray[1] + '.' + regExpExecArray[2] + '.' + regExpExecArray[3];
			}
			break;
	}

	var cl = {
		screen: screenSize,
		browser: browser,
		browserVersion: version,
		browserMajorVersion: majorVersion,
		mobile: mobile,
		os: os,
		osVersion: osVersion,
		cookies: cookieEnabled
	};

	return cl;
}

export async function collectFingerprint() {
	// check if cookie exists
	if (document.cookie.includes('scheckfp')) {
		return document.cookie.split('scheckfp=')[1];
	}

	//plugin list
	var x = navigator.plugins.length;
	var plugins = '';
	var fonts = [];
	var fontsResult = '';

	for (var i = 0; i < x; i++) {
		plugins += navigator.plugins[i].name + '~';
	}

	//font list
	var strOnError, style, count, template, fragment, divs, font, div, body, result, e;

	strOnError = 'Error';
	style = null;
	font = null;
	count = 0;
	template = null;
	divs = null;
	e = null;
	div = null;
	body = null;
	i = 0;

	try {
		style = 'position: absolute; visibility: hidden; display: block !important';
		fonts = [
			'Abadi MT Condensed Light',
			'Adobe Fangsong Std',
			'Adobe Hebrew',
			'Adobe Ming Std',
			'Agency FB',
			'Aharoni',
			'Andalus',
			'Angsana New',
			'AngsanaUPC',
			'Aparajita',
			'Arab',
			'Arabic Transparent',
			'Arabic Typesetting',
			'Arial Baltic',
			'Arial Black',
			'Arial CE',
			'Arial CYR',
			'Arial Greek',
			'Arial TUR',
			'Arial',
			'Batang',
			'BatangChe',
			'Bauhaus 93',
			'Bell MT',
			'Bitstream Vera Serif',
			'Bodoni MT',
			'Bookman Old Style',
			'Braggadocio',
			'Broadway',
			'Browallia New',
			'BrowalliaUPC',
			'Calibri Light',
			'Calibri',
			'Californian FB',
			'Cambria Math',
			'Cambria',
			'Candara',
			'Castellar',
			'Casual',
			'Centaur',
			'Century Gothic',
			'Chalkduster',
			'Colonna MT',
			'Comic Sans MS',
			'Consolas',
			'Constantia',
			'Copperplate Gothic Light',
			'Corbel',
			'Cordia New',
			'CordiaUPC',
			'Courier New Baltic',
			'Courier New CE',
			'Courier New CYR',
			'Courier New Greek',
			'Courier New TUR',
			'Courier New',
			'DFKai-SB',
			'DaunPenh',
			'David',
			'DejaVu LGC Sans Mono',
			'Desdemona',
			'DilleniaUPC',
			'DokChampa',
			'Dotum',
			'DotumChe',
			'Ebrima',
			'Engravers MT',
			'Eras Bold ITC',
			'Estrangelo Edessa',
			'EucrosiaUPC',
			'Euphemia',
			'Eurostile',
			'FangSong',
			'Forte',
			'FrankRuehl',
			'Franklin Gothic Heavy',
			'Franklin Gothic Medium',
			'FreesiaUPC',
			'French Script MT',
			'Gabriola',
			'Gautami',
			'Georgia',
			'Gigi',
			'Gisha',
			'Goudy Old Style',
			'Gulim',
			'GulimChe',
			'GungSeo',
			'Gungsuh',
			'GungsuhChe',
			'Haettenschweiler',
			'Harrington',
			'Hei S',
			'HeiT',
			'Heisei Kaku Gothic',
			'Hiragino Sans GB',
			'Impact',
			'Informal Roman',
			'IrisUPC',
			'Iskoola Pota',
			'JasmineUPC',
			'KacstOne',
			'KaiTi',
			'Kalinga',
			'Kartika',
			'Khmer UI',
			'Kino MT',
			'KodchiangUPC',
			'Kokila',
			'Kozuka Gothic Pr6N',
			'Lao UI',
			'Latha',
			'Leelawadee',
			'Levenim MT',
			'LilyUPC',
			'Lohit Gujarati',
			'Loma',
			'Lucida Bright',
			'Lucida Console',
			'Lucida Fax',
			'Lucida Sans Unicode',
			'MS Gothic',
			'MS Mincho',
			'MS PGothic',
			'MS PMincho',
			'MS Reference Sans Serif',
			'MS UI Gothic',
			'MV Boli',
			'Magneto',
			'Malgun Gothic',
			'Mangal',
			'Marlett',
			'Matura MT Script Capitals',
			'Meiryo UI',
			'Meiryo',
			'Menlo',
			'Microsoft Himalaya',
			'Microsoft JhengHei',
			'Microsoft New Tai Lue',
			'Microsoft PhagsPa',
			'Microsoft Sans Serif',
			'Microsoft Tai Le',
			'Microsoft Uighur',
			'Microsoft YaHei',
			'Microsoft Yi Baiti',
			'MingLiU',
			'MingLiU-ExtB',
			'MingLiU_HKSCS',
			'MingLiU_HKSCS-ExtB',
			'Miriam Fixed',
			'Miriam',
			'Mongolian Baiti',
			'MoolBoran',
			'NSimSun',
			'Narkisim',
			'News Gothic MT',
			'Niagara Solid',
			'Nyala',
			'PMingLiU',
			'PMingLiU-ExtB',
			'Palace Script MT',
			'Palatino Linotype',
			'Papyrus',
			'Perpetua',
			'Plantagenet Cherokee',
			'Playbill',
			'Prelude Bold',
			'Prelude Condensed Bold',
			'Prelude Condensed Medium',
			'Prelude Medium',
			'PreludeCompressedWGL Black',
			'PreludeCompressedWGL Bold',
			'PreludeCompressedWGL Light',
			'PreludeCompressedWGL Medium',
			'PreludeCondensedWGL Black',
			'PreludeCondensedWGL Bold',
			'PreludeCondensedWGL Light',
			'PreludeCondensedWGL Medium',
			'PreludeWGL Black',
			'PreludeWGL Bold',
			'PreludeWGL Light',
			'PreludeWGL Medium',
			'Raavi',
			'Rachana',
			'Rockwell',
			'Rod',
			'Sakkal Majalla',
			'Sawasdee',
			'Script MT Bold',
			'Segoe Print',
			'Segoe Script',
			'Segoe UI Light',
			'Segoe UI Semibold',
			'Segoe UI Symbol',
			'Segoe UI',
			'Shonar Bangla',
			'Showcard Gothic',
			'Shruti',
			'SimHei',
			'SimSun',
			'SimSun-ExtB',
			'Simplified Arabic Fixed',
			'Simplified Arabic',
			'Snap ITC',
			'Sylfaen',
			'Symbol',
			'Tahoma',
			'Times New Roman Baltic',
			'Times New Roman CE',
			'Times New Roman CYR',
			'Times New Roman Greek',
			'Times New Roman TUR',
			'Times New Roman',
			'TlwgMono',
			'Traditional Arabic',
			'Trebuchet MS',
			'Tunga',
			'Tw Cen MT Condensed Extra Bold',
			'Ubuntu',
			'Umpush',
			'Univers',
			'Utopia',
			'Utsaah',
			'Vani',
			'Verdana',
			'Vijaya',
			'Vladimir Script',
			'Vrinda',
			'Webdings',
			'Wide Latin',
			'Wingdings'
		];
		count = fonts.length;
		template =
			'<b style="display:inline !important; width:auto !important; font:normal 10px/1 \'X\',sans-serif !important">ww</b>' +
			'<b style="display:inline !important; width:auto !important; font:normal 10px/1 \'X\',monospace !important">ww</b>';
		fragment = document.createDocumentFragment();
		divs = [];
		for (i = 0; i < count; i = i + 1) {
			font = fonts[i];
			div = document.createElement('div');
			font = font.replace(/['"<>]/g, '');
			div.innerHTML = template.replace(/X/g, font);
			div.style.cssText = style;
			fragment.appendChild(div);
			divs.push(div);
		}
		body = document.body;
		body.insertBefore(fragment, body.firstChild);
		result = [];
		for (i = 0; i < count; i = i + 1) {
			e = divs[i].getElementsByTagName('b');
			if (e[0].offsetWidth === e[1].offsetWidth) {
				result.push(fonts[i]);
			}
		}
		// do not combine these two loops, remove child will cause reflow
		// and induce severe performance hit
		for (i = 0; i < count; i = i + 1) {
			body.removeChild(divs[i]);
		}
		fontsResult = result.join('|');
	} catch (err) {
		fontsResult = strOnError;
	}

	try {
		//canvas
		var canvas = document.createElement('canvas');
		canvas.width = 330;
		canvas.height = 65;
		var context = canvas.getContext('2d');
		if (context) {
			context.fillStyle = 'blue';
			context.font = '18px FAKE';
			context.fillText('Cwm fjordbank glyphs vext quiz, \uD83D\uDE00\uD83D\uDE03', 10, 20);
			context.font = '18px Arial';
			context.fillText('Cwm fjordbank glyphs vext quiz, \uD83D\uDE00\uD83D\uDE03', 10, 50);
		}

		var dataURL = canvas.toDataURL();

		//additional parameters
		var jscd = client();

		var text =
			'plugins=' +
			plugins +
			'&fonts=' +
			fontsResult +
			'&os=' +
			jscd.os +
			'&osVersion=' +
			jscd.osVersion +
			'&browser=' +
			jscd.browser +
			'&browserVersion=' +
			jscd.browserMajorVersion +
			'&mobile=' +
			jscd.mobile +
			'&cookies=' +
			jscd.cookies +
			'&resolution=' +
			jscd.screen +
			'&canvas=' +
			dataURL;

		// set cookie
		document.cookie = 'scheckfp=' + text + '; expires=' + new Date(Date.now() + 48 * 60 * 60 * 1000).toUTCString() + '; path=/';
		return text;
	} catch (err) {
		console.log(err);

		return '';
	}
}
