import type { CapacitorConfig } from '@capacitor/cli';

const config: CapacitorConfig = {
  appId: 'com.bba.app',
  appName: 'BBA',
  webDir: 'build',
  bundledWebRuntime: false,
  server: {
    url: "http://10.0.2.2:5001",
    cleartext: true
  }
};

export default config;
