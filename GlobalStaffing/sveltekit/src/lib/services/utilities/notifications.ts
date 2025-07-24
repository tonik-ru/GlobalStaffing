import { themeData } from './stores';
import { get, writable } from 'svelte/store';
import Storage from './storage';
import { dateNowUTC } from './dates';

let storage: undefined | Storage;

export const notificationSupportCheck = async () => {
	if ('Notification' in window) {
		if (Notification.permission === 'default') {
			Notification.requestPermission().then((permission) => {
				if (permission === 'granted') {
					const state = get(themeData);
					nativeNotificationsAllowed.set(true);
					new Notification(`Notifications Approved`, {
						body: `Notifications approval received for ${state.domain.name ?? 'Web Application'}`,
						icon: `/ContentTheme/${state.domain.id}/favicon/favicon.ico`
					});
				}
			});
		} else if (Notification.permission === 'granted') {
			nativeNotificationsAllowed.set(true);
			return true;
		}
	}
	return false;
};

export function nativeNotificationTrigger(config: {
	category: 'transaction' | 'approval' | 'info';
	title: string;
	body?: string;
	kind?: 'error' | 'warning' | 'info';
	id: number | string;
	value: string | number;
}) {
	const { category, title, body, kind } = config;
	const supported = get(nativeNotificationsAllowed);
	if (!supported) {
		return;
	}
	const state = get(themeData);
	let _icon = `/ContentTheme/${state.domain.id}/favicon/favicon.ico`;
	if (kind === 'error') {
		config.title = '🔴 ' + title;
	}
	if (!storage) {
		storage = new Storage();
	}
	let trigger = true;
	let nativeNotifications = JSON.parse(storage.get('nativeNotifications') ?? `[${dateNowUTC()}]`);
	const storedDate = nativeNotifications[0];
	if (typeof storedDate === 'number' && storedDate < dateNowUTC() - 24 * 60 * 60 * 1000) {
		nativeNotifications = [dateNowUTC()];
	}
	if (nativeNotifications.find((item: any) => item === `${config.category}-${config.kind}-${config.id}-${config.value}`)) {
		trigger = false;
	} else {
		nativeNotifications.push(`${config.category}-${config.kind}-${config.id}-${config.value}`);
		storage.set('nativeNotifications', JSON.stringify(nativeNotifications));
	}

	if (trigger) {
		new Notification(config.title, { body: config.body ?? '', icon: _icon });
	}
}

export const nativeNotificationsAllowed = writable(false);
