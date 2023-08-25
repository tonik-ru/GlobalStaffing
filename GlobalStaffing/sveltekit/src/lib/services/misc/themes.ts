export const themeIDs = {
	1: { domain: 'account.chimpion.io', name: 'BBA Technology', api: 'api.chimpion.io', cf: 'sce' }, // move to zepyhr?
	2: { domain: 'portal.globalstaffing.io', name: 'Global Staffing', api: 'api.globalstaffing.io', cf: 'Cochain' }, // move to zepyhr?
	// 5: { domain: 'admin.wattumone.com', name: 'Mining One', api: 'api.wattumone.com' }, // REMOVE?
	6: { domain: 'www.ezblockchainapp.com', name: 'EZ Blockchain', api: 'api.ezblockchainapp.com', cf: 'EZBlockChain' }, // move to mintindome CF?
	7: { domain: 'www.adblockchainaccount.com', name: 'ADBlockchain Bank', api: 'api.adblockchainaccount.com', cf: 'adbanking' }, // REMOVE?
	8: { domain: 'www.hashswaps.com', name: 'Hashswaps', api: 'api.hashswaps.com', cf: 'Cochain' }, // REMOVE?
	9: { domain: 'www.coretechminingapp.com', name: 'Coretech Mining', api: 'api.coretechminingapp.com', cf: 'coretech' }, // move to mintindome CF?
	10: { domain: 'dashboard.mintingdome.com', name: 'Minting Dome', api: 'api.mintingdome.com', cf: 'mintingdome' },
	11: { domain: 'www.zephyrmining.com', name: 'Zephyr Mining', api: 'api.zephyrmining.com', cf: 'zephyr' }
};

export let themeBuildProcess = (appVersionND?) => {
	let array: any[] = [];
	const appV = appVersionND ? appVersionND : Math.floor(Math.random() * 10000);
	for (let a of Object.keys(themeIDs)) {
		array.push({ preserveTimestamps: true, src: [`src/assets/ContentTheme/${a}/*/`, `src/assets/ContentTheme/${a}/!(webapp-theme.css)`], dest: `./ContentTheme/${a}` });
		array.push({ preserveTimestamps: true, src: `src/assets/ContentTheme/${a}/webapp-theme.css`, dest: `./ContentTheme/${a}/`, rename: `webapp-theme-${appV}.css` });
	}
	return array;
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
		this.themeName = themeIDs[this.themeID].name;
		switch (this.themeID) {
			case 1: // CHIMPION
				this.maskIconColor = '#5bbad5';
				this.tileColor = '#2d89ef';
				this.themeColor = '#FFFFFF';
				this.statusBarColor = '#FFFFFF';
				this.statusBarColor_dark = '#272633';
				this.bgPanelsColor = '#214EE2';
				this.bgPanelsColor_dark = '#060d1a';
				break;
			case 2: // GS
				this.maskIconColor = '#5bbad5';
				this.tileColor = '#2b5797';
				this.themeColor = '#FFFFFF';
				this.statusBarColor = '#FFFFFF';
				this.statusBarColor_dark = '#272633';
				this.bgPanelsColor = '#214EE2';
				this.bgPanelsColor_dark = '#060d1a';
				break;
			// case 5: // WATTUM
			// 	this.themeName = 'Mining One';
			// 	this.maskIconColor = '#5bbad5';
			// 	this.tileColor = '#ffc40d';
			// 	this.themeColor = '#FFFFFF';
			// 	this.statusBarColor = '#FFFFFF';
			// 	this.statusBarColor_dark = '#272633';
			// 	this.bgPanelsColor = '#FFD527';
			// 	this.bgPanelsColor_dark = '#060d1a';
			// 	break;
			case 6: // EZBLOCKCHAIN
				this.maskIconColor = '#5bbad5';
				this.tileColor = '#2d89ef';
				this.themeColor = '#FFFFFF';
				this.statusBarColor = '#FFFFFF';
				this.statusBarColor_dark = '#272633';
				this.bgPanelsColor = '#214EE2';
				this.bgPanelsColor_dark = '#060d1a';
				break;
			case 7: //  www.adblockchainaccount.com
				this.maskIconColor = '#5bbad5';
				this.tileColor = '#2d89ef';
				this.themeColor = '#FFFFFF';
				this.statusBarColor = '#FFFFFF';
				this.statusBarColor_dark = '#272633';
				this.bgPanelsColor = '#214EE2';
				this.bgPanelsColor_dark = '#060d1a';
				break;
			case 8: // Hashswaps
				this.maskIconColor = '#5bbad5';
				this.tileColor = '#ffc40d';
				this.themeColor = '#FFFFFF';
				this.statusBarColor = '#FFFFFF';
				this.statusBarColor_dark = '#272633';
				this.bgPanelsColor = '#FFD527';
				this.bgPanelsColor_dark = '#060d1a';
				break;
			case 9: // www.coretechminingapp.com
				this.maskIconColor = '#5bbad5';
				this.tileColor = '#ffc40d';
				this.themeColor = '#FFFFFF';
				this.statusBarColor = '#FFFFFF';
				this.statusBarColor_dark = '#272633';
				this.bgPanelsColor = '#FFD527';
				this.bgPanelsColor_dark = '#060d1a';
				break;
			case 10: // Minting Dome
				this.maskIconColor = '#5bbad5';
				this.tileColor = '#2d89ef';
				this.themeColor = '#FFFFFF';
				this.statusBarColor = '#FFFFFF';
				this.statusBarColor_dark = '#272633';
				this.bgPanelsColor = '#214EE2';
				this.bgPanelsColor_dark = '#060d1a';
				break;
			case 11: // Zephyr Mining
				this.maskIconColor = '#5bbad5';
				this.tileColor = '#2d89ef';
				this.themeColor = '#FFFFFF';
				this.statusBarColor = '#FFFFFF';
				this.statusBarColor_dark = '#272633';
				this.bgPanelsColor = '#214EE2';
				this.bgPanelsColor_dark = '#060d1a';
				break;
			default:
				this.maskIconColor = '#5bbad5';
				this.tileColor = '#2d89ef';
				this.themeColor = '#FFFFFF';
				this.statusBarColor = '#FFFFFF';
				this.statusBarColor_dark = '#272633';
				this.bgPanelsColor = '#214EE2';
				this.bgPanelsColor_dark = '#060d1a';
		}
		return this;
	}
}
