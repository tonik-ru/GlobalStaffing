import type { CapacitorConfig } from '@capacitor/cli';

const config: CapacitorConfig = {
  appId: 'com.bba.app',
  appName: 'BBA',
  webDir: 'build',
  bundledWebRuntime: false,
  server: {
		hostname: "10.0.2.2:5001"
	}
};

export default config;
