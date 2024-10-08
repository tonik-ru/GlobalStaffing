import type { PlaywrightTestConfig } from '@playwright/test';

const config: PlaywrightTestConfig = {
	webServer: {
		command: 'npm run dev',
		// port: 4173
		url: 'http://localhost:5555',
		reuseExistingServer: !process.env.CI
	},
	use: {
		ignoreHTTPSErrors: true, // in case your certificate isn't properly signed
		baseURL: 'https://localhost:5555',
	  },
	testDir: 'tests',
	testMatch: /(.+\.)?(test|spec)\.[jt]s/
};

export default config;
