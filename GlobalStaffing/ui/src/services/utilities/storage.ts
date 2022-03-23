export default class Storage {
    platform;
    
    constructor() {
        this.platform = process.env.DEVICE;
    }

    get(key) {
        return localStorage.getItem(key);
    }

    set(key, value) {
        localStorage.setItem(key, value);
    }

    remove(key) {
        localStorage.removeItem(key);
    }

    setCookie(name: string, value: string, expireDays: number = 1) {
        const date = new Date();
        // Set it expire // default 1 day
        date.setTime(date.getTime() + (expireDays * 86400000));
        if (this.platform === "desktop") {
            document.cookie = name+"="+value+"; expires="+date.toUTCString()+"; path=/";
        } else {
            localStorage.setItem("__cookie__" + name, JSON.stringify({value, expire: date.getTime()}) )
        }
    }
        
    getCookie(name: string) {
        if (this.platform === "desktop") {
            const value = "; " + document.cookie;
            const parts = value.split("; " + name + "=");
            
            if (parts.length == 2) {
                return parts.pop().split(";").shift();
            }
            return null;
        } else {
            let value: any = localStorage.getItem("__cookie__" + name);
            try {
                value = JSON.parse(value);
                if (value && value.expire >= Date.now()) {
                    return value.value;
                }
            } catch(error) {
                console.log(error);
            }

            localStorage.removeItem("__cookie__" + name);
            return null;
        }
    }

    deleteCookie(name: string) {
        if (this.platform === "desktop") {
            const date = new Date();
            // Set it expire in -1 days
            date.setTime(date.getTime() + (-1 * 24 * 60 * 60 * 1000));
            // Set it
            document.cookie = name+"=; expires="+date.toUTCString()+"; path=/";
        } else {
            localStorage.removeItem(name);
        }
    }
    
}