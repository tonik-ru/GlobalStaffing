import { get } from 'svelte/store';
import { domains } from '../utilities/stores';

export let themeBuildProcess = (appVersionND, listDomains) => {
	let array: any[] = [];
	const appV = appVersionND ? appVersionND : Math.floor(Math.random() * 10000);
	for (let domain of listDomains) {
		array.push({ preserveTimestamps: true, src: [`src/assets/ContentTheme/${domain.id}/*/`, `src/assets/ContentTheme/${domain.id}/!(webapp-theme.css)`], dest: `./ContentTheme/${domain.id}` });
		array.push({ preserveTimestamps: true, src: `src/assets/ContentTheme/${domain.id}/webapp-theme.css`, dest: `./ContentTheme/${domain.id}/`, rename: `webapp-theme-${appV}.css` });
	}
	return array;
};
export default class Theme {
	themeID = 2;
	domains = get(domains);
	themeName = '';
	maskIconColor = '';
	tileColor = '';
	themeColor = '';

	statusBarColor = '';
	statusBarColor_dark = '';
	bgPanelsColor = '';
	bgPanelsColor_dark = '';

	metaContent = '';

	constructor(themeID: number) {
		this.themeID = themeID;
		this.themeName = this.domains.find((i) => i.id === this.themeID)?.name ?? '';
		this.metaContent = this.domains.find((i) => i.id === this.themeID)?.meta_content ?? '';

		switch (this.themeID) {
			case 1: // CHIMP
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
