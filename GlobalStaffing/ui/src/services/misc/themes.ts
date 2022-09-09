export default class Theme {
    themeID;
    themeName;
    themeSettings;
    maskIconColor;
    tileColor;
    themeColor;

    constructor(themeID) {
        this.themeID = themeID;
        this.themeSettings = {}
        switch (this.themeID) {
            case 1: // CHIMPION
                this.themeSettings.themeName = "BBA Technology";
                this.themeSettings.maskIconColor = "#5bbad5";
                this.themeSettings.tileColor = "#2d89ef";
                this.themeSettings.themeColor = "#ffffff"
                break;
                case 2: // GS
                this.themeSettings.themeName = "Global Staffing";
                this.themeSettings.maskIconColor = "#5bbad5";
                this.themeSettings.tileColor = "#2b5797";
                this.themeSettings.themeColor = "#ffffff"
                break;
                case 5: // WATTUM
                this.themeSettings.themeName = "Wattum One";
                this.themeSettings.maskIconColor = "#5bbad5";
                this.themeSettings.tileColor = "#ffc40d";
                this.themeSettings.themeColor = "#ffffff"
                break;
        }
        return this.themeSettings;
    }

}

