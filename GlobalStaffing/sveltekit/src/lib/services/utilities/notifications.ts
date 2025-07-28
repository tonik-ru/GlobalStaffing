import { themeData } from './stores';
import { get, writable } from 'svelte/store';
import Storage from './storage';
import { dateNowUTC } from './dates';

let storage: undefined | Storage;

export const setAllowNotificationCookie = (allow: boolean) => {
	if (!storage) {
		storage = new Storage();
	}
	if (allow) {
		storage.setCookie('nativeNotifications', 'true', 60 * 60 * 24 * 3000);
	} else {
		storage.setCookie('nativeNotifications', 'false', 60 * 60 * 24 * 30);
	}
};

export const notificationSupportCheck = async () => {
	if ('Notification' in window) {
		if (Notification.permission === 'default') {
			Notification.requestPermission().then((permission) => {
				if (permission === 'granted') {
					const state = get(themeData);
					setAllowNotificationCookie(true);
					new Notification(`Notifications Approved`, {
						body: `Notifications approval received for ${state.domain.name ?? 'Web Application'}`,
						icon: `/ContentTheme/${state.domain.id}/favicon/favicon.ico`
					});
				}
			});
		} else if (Notification.permission === 'granted') {
			setAllowNotificationCookie(true);
			return true;
		}
	}
	return false;
};

export async function nativeNotificationTrigger(config: {
	category: 'transaction' | 'approval' | 'info';
	title: string;
	body?: string;
	kind?: 'error' | 'warning' | 'info';
	id: number | string;
	value: string | number;
	singleAlert?: boolean;
}) {
	const { category, title, body, kind, singleAlert } = config;
	const supported = (Notification.permission === 'granted' || Notification.permission === 'default') && storage?.getCookie('nativeNotifications') !== 'false';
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
	let _singleAlert = singleAlert;
	if (_singleAlert === undefined) {
		_singleAlert = true;
	}

	let trigger = true;
	if (_singleAlert) {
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
	}

	if (trigger) {
		new Notification(config.title, { body: config.body ?? '', icon: _icon });
	}
}
