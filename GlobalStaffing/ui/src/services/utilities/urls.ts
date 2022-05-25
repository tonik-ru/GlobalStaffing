import { isProduction } from "./general";

export const CUSTOM_DOMAIN = 'https://www.globaltest.com';
export const LOCAL_DOMAIN = 'http://192.168.1.66:45467';
export const LOCATION_ORIGIN = location.origin;
export const MW = isProduction ? 'https://172.20.100.91:5557' : 'http://localhost:5557'; 