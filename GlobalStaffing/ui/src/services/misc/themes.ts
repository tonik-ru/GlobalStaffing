export const themeIDByDomain = {
	'portal.globalstaffing.io': 2,
	'account.chimpion.io': 1,
	'admin.wattumone.com': 5,
	'www.globaltest.com': 1,
	'192.168.1.168:45455': 1,
	'localhost:5555': 1,
	'127.0.0.1:5555': 1,
	'www.ezblockchainapp.com': 6,
};

export default class Theme {
	themeID;
	themeName;
	themeSettings;
	maskIconColor;
	tileColor;
	themeColor;

	statusBarColor;
	statusBarColor_dark;
	bgPanelsColor;
	bgPanelsColor_dark;

	constructor(themeID) {
		this.themeID = themeID;
		this.themeSettings = {};
		switch (this.themeID) {
			case 1: // CHIMPION
				this.themeSettings.themeName = 'BBA Technology';
				this.themeSettings.maskIconColor = '#5bbad5';
				this.themeSettings.tileColor = '#2d89ef';
				this.themeSettings.themeColor = '#FFFFFF';
				this.themeSettings.statusBarColor = '#FFFFFF';
				this.themeSettings.statusBarColor_dark = '#272633';
				this.themeSettings.bgPanelsColor = '#214EE2';
				this.themeSettings.bgPanelsColor_dark = '#060d1a';
				break;
			case 2: // GS
				this.themeSettings.themeName = 'Global Staffing';
				this.themeSettings.maskIconColor = '#5bbad5';
				this.themeSettings.tileColor = '#2b5797';
				this.themeSettings.themeColor = '#FFFFFF';
				this.themeSettings.statusBarColor = '#FFFFFF';
				this.themeSettings.statusBarColor_dark = '#272633';
				this.themeSettings.bgPanelsColor = '#214EE2';
				this.themeSettings.bgPanelsColor_dark = '#060d1a';
				break;
			case 5: // WATTUM
				this.themeSettings.themeName = 'Mining One';
				this.themeSettings.maskIconColor = '#5bbad5';
				this.themeSettings.tileColor = '#ffc40d';
				this.themeSettings.themeColor = '#FFFFFF';
				this.themeSettings.statusBarColor = '#FFFFFF';
				this.themeSettings.statusBarColor_dark = '#272633';
				this.themeSettings.bgPanelsColor = '#FFD527';
				this.themeSettings.bgPanelsColor_dark = '#060d1a';
				break;
			case 6: // EZBLOCKCHAIN
				this.themeSettings.themeName = 'EZ Blockchain';
				this.themeSettings.maskIconColor = '#5bbad5';
				this.themeSettings.tileColor = '#2d89ef';
				this.themeSettings.themeColor = '#FFFFFF';
				this.themeSettings.statusBarColor = '#FFFFFF';
				this.themeSettings.statusBarColor_dark = '#272633';
				this.themeSettings.bgPanelsColor = '#214EE2';
				this.themeSettings.bgPanelsColor_dark = '#060d1a';
				break;
		}
		return this.themeSettings;
	}
}
