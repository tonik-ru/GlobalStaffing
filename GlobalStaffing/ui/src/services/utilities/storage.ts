class Storage {
    platform;
    constructor() {
        this.platform = process.env.DEVICE;
    }
    get(key) {
        if (this.platform == "desktop") {
            return localStorage.getItem(key);
        }
    }
    set(key,value) {
        if (this.platform == "desktop") {
            localStorage.setItem(key,value);
        }
    }
    remove(key) {
        if (this.platform == "desktop") {
            localStorage.removeItem(key);
        }
    }
}

export default new Storage();