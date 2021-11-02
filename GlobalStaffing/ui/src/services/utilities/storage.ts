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

    setCookie(name: string, val: string, expireDays: number = 1) {
        const date = new Date();
        const value = val;
        // Set it expire // default 1 day
        date.setTime(date.getTime() + (expireDays * 86400000));
        document.cookie = name+"="+value+"; expires="+date.toUTCString()+"; path=/";
    }

    getCookie(name: string) {
        const value = "; " + document.cookie;
        const parts = value.split("; " + name + "=");
        
        if (parts.length == 2) {
            return parts.pop().split(";").shift();
        }
    }

    deleteCookie(name: string) {
        const date = new Date();
        // Set it expire in -1 days
        date.setTime(date.getTime() + (-1 * 24 * 60 * 60 * 1000));
        // Set it
        document.cookie = name+"=; expires="+date.toUTCString()+"; path=/";
    }
    
}

export default new Storage();