import { get } from 'svelte/store';
import * as Sentry from '@sentry/svelte';
// import { env } from "$env/dynamic/public";
import { isProduction } from './utilities/general';
import { permissions } from './utilities/permissions';
import { accountInformation } from './utilities/stores';
import { eTestingLevel } from './misc/types';

export const sentryInit = async () => {
	try {
		const userPermissions = get(permissions);
		const userAccountInformation = get(accountInformation);
		const disableReplay =
			userPermissions.tester ||
			userPermissions.testingLevel === eTestingLevel.Alpha ||
			userPermissions.testingLevel === eTestingLevel.Beta ||
			userAccountInformation.customerName?.toLowerCase()?.includes('bcd');
		Sentry.init({
			dsn: 'https://bca6a69ac1dd93be43f68b2816721820@o4508008703459328.ingest.us.sentry.io/4508008798945280',
			integrations: [
				Sentry.browserTracingIntegration(),
				Sentry.replayIntegration({ maskAllInputs: true, maskAllText: true, blockAllMedia: true }),
				Sentry.consoleLoggingIntegration({ levels: ['error'] })
			],
			environment: isProduction ? 'production' : 'development',
			release: process.env.__AppVersion__,

			enableLogs: true,
			// Tracing
			tracesSampleRate: disableReplay ? 0 : 1.0, //  Capture 100% of the transactions
			// Set 'tracePropagationTargets' to control for which URLs distributed tracing should be enabled
			tracePropagationTargets: ['localhost', /^https:\/\/yourserver\.io\/api/],
			// Session Replay
			replaysSessionSampleRate: disableReplay ? 0 : 0.1, // This sets the sample rate at 10%. You may want to change it to 100% while in development and then sample at a lower rate in production.
			replaysOnErrorSampleRate: disableReplay ? 0 : 1.0, // If you're not already sampling the entire session, change the sample rate to 100% when sampling sessions where errors occur.
			ignoreErrors: ['AbortError', 'globaltest', 'localhost', 'service-worker', '.ico', '404 (Not Found)', 'stage.', 'devtunnels.ms']
		});
		// Sentry.logger.info('User triggered test log', { log_source: 'sentry_test' });

		return true;
		//   sentrySetTag("test", "adsadasdasdas");
	} catch (error) {
		throw new Error(`Sentry initialization failed: ${error}`);
	}
};

export const sentrySetTag = (name: string, value: string) => {
	try {
		Sentry.setTag(name, value);
	} catch (error) {
		throw new Error(`Sentry setTag failed: ${error}`);
	}
};
