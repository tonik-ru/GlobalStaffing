export const themeIDByDomain = {
	'portal.globalstaffing.io': 2,
	'account.chimpion.io': 1,
	'admin.wattumone.com': 5,
	'www.globaltest.com': 1,
	'192.168.1.168:45455': 1,
	'localhost:5555': 1,
	'127.0.0.1:5555': 1,
};

export default class Theme {
	themeID = 2;
	themeName = '';
	maskIconColor = '';
	tileColor = '';
	themeColor = '';

	statusBarColor = '';
	statusBarColor_dark = '';
	bgPanelsColor = '';
	bgPanelsColor_dark = '';

	constructor(themeID: number) {
		this.themeID = themeID;
		switch (this.themeID) {
			case 1: // CHIMPION
				this.themeName = 'BBA Technology';
				this.maskIconColor = '#5bbad5';
				this.tileColor = '#2d89ef';
				this.themeColor = '#FFFFFF';
				this.statusBarColor = '#FFFFFF';
				this.statusBarColor_dark = '#272633';
				this.bgPanelsColor = '#214EE2';
				this.bgPanelsColor_dark = '#060d1a';
				break;
			case 2: // GS
				this.themeName = 'Global Staffing';
				this.maskIconColor = '#5bbad5';
				this.tileColor = '#2b5797';
				this.themeColor = '#FFFFFF';
				this.statusBarColor = '#FFFFFF';
				this.statusBarColor_dark = '#272633';
				this.bgPanelsColor = '#214EE2';
				this.bgPanelsColor_dark = '#060d1a';
				break;
			case 5: // WATTUM
				this.themeName = 'Wattum One';
				this.maskIconColor = '#5bbad5';
				this.tileColor = '#ffc40d';
				this.themeColor = '#FFFFFF';
				this.statusBarColor = '#FFFFFF';
				this.statusBarColor_dark = '#272633';
				this.bgPanelsColor = '#FFD527';
				this.bgPanelsColor_dark = '#060d1a';
				break;
		}
		return this;
	}
}
