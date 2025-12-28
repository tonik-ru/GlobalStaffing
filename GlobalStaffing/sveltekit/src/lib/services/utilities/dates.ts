export const dateNowUTC = () => {
	return Date.now();
};
export const dateNowUTCToString = () => {
	return new Date(Date.now()).toUTCString();
};
export const dateNowNoTimeUTCToString = () => {
	return new Date().toISOString().split('T')[0];
};

// Helper function to convert EST/EDT time string to UTC
const convertESTToUTC = (estDateString: string): Date => {
	// Parse the date string components and interpret them as America/New_York timezone
	// This properly handles both EST (UTC-5) and EDT (UTC-4) with DST transitions

	// Parse ISO string manually to avoid browser timezone interpretation
	const match = estDateString.match(/^(\d{4})-(\d{2})-(\d{2})(?:T(\d{2}):(\d{2}):(\d{2})(?:\.(\d+))?)?/);
	if (!match) {
		// Fallback to Date constructor if format doesn't match
		return new Date(estDateString);
	}

	const year = parseInt(match[1], 10);
	const month = parseInt(match[2], 10) - 1; // Months are 0-indexed
	const day = parseInt(match[3], 10);
	const hours = parseInt(match[4] || '0', 10);
	const minutes = parseInt(match[5] || '0', 10);
	const seconds = parseInt(match[6] || '0', 10);
	const ms = match[7] ? parseInt(match[7].padEnd(3, '0').slice(0, 3), 10) : 0;

	// Check if date is in DST (second Sunday in March 2:00 AM to first Sunday in November 2:00 AM)
	const isDST = (): boolean => {
		// DST starts: second Sunday in March at 2:00 AM
		const marchFirstDay = new Date(year, 2, 1).getDay();
		const marchFirstSunday = 1 + ((7 - marchFirstDay) % 7);
		const dstStartDay = marchFirstSunday + 7; // Second Sunday
		const dstStartDate = new Date(year, 2, dstStartDay, 2, 0, 0);

		// DST ends: first Sunday in November at 2:00 AM
		const novFirstDay = new Date(year, 10, 1).getDay();
		const dstEndDay = 1 + ((7 - novFirstDay) % 7); // First Sunday
		const dstEndDate = new Date(year, 10, dstEndDay, 2, 0, 0);

		const checkDate = new Date(year, month, day, hours, minutes, seconds, ms);
		return checkDate >= dstStartDate && checkDate < dstEndDate;
	};

	// Determine offset: EDT is UTC-4, EST is UTC-5
	const offset = isDST() ? 4 : 5;

	// Create UTC date by treating input as EST/EDT and adding the offset
	return new Date(Date.UTC(year, month, day, hours + offset, minutes, seconds, ms));
};

// Helper function to handle timezone detection and conversion
const parseWithTimezone = (date: string | number | Date): Date => {
	if (typeof date === 'string') {
		// Check for timezone indicators: Z, +, or - (after position 10 to avoid date separators)
		const hasTimezone = date.includes('Z') || date.includes('+') || date.includes('-', 10);

		if (hasTimezone) {
			// Date string has timezone info, use it directly
			return new Date(date);
		} else {
			// No timezone info, assume EST and convert to UTC
			return convertESTToUTC(date);
		}
	} else {
		// For non-string dates, use standard conversion
		return new Date(date);
	}
};

export const dateConvertToUTC = (date: string | number | Date) => {
	return parseWithTimezone(date).getTime();
};

export const dateConvertToUTCString = (date: string | number | Date) => {
	return parseWithTimezone(date).toUTCString();
};

export const dateNowUTCMinusDays = (days: number) => {
	return Date.now() - days * 24 * 60 * 60 * 1000;
};
export const dateNowUTCMinusDaysString = (days: number) => {
	return new Date(dateNowUTCMinusDays(days)).toUTCString();
};

export const dateNowNoTimeUTCMinusDays = (days: number) => {
	return Date.now() - days * 24 * 60 * 60 * 1000;
};

export const dateNowNoTimeUTCMinusDaysString = (days: number) => {
	return new Date(dateNowNoTimeUTCMinusDays(days)).toISOString().split('T')[0];
};

export class Dates {
	static DueDays(initDate: string | number | Date, dueDate: string | number | Date) {
		const oneDay = 24 * 60 * 60 * 1000; // hours*minutes*seconds*milliseconds
		const firstDate = parseWithTimezone(dueDate).getTime();
		const secondDate = parseWithTimezone(initDate).getTime();

		const dueD = Math.round(Math.abs((firstDate - secondDate) / oneDay));
		let response = '';
		if (dueD <= 0) {
			response = 'Overdue';
		} else {
			response = 'Due in ' + dueD + ' day' + (dueD > 1 ? 's' : '');
		}
		return response;
	}

	static TimeAgo(pastDate: string | number | Date) {
		const now = new Date();
		const nowUTC = Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), now.getUTCDate(), now.getUTCHours(), now.getUTCMinutes(), now.getUTCSeconds());

		const past = parseWithTimezone(pastDate);
		const pastUTC = Date.UTC(past.getUTCFullYear(), past.getUTCMonth(), past.getUTCDate(), past.getUTCHours(), past.getUTCMinutes(), past.getUTCSeconds());

		const differenceInSeconds = Math.floor((nowUTC - pastUTC) / 1000);
		if (differenceInSeconds <= 0) {
			return 'Just now';
		}

		const f = (property: number, end: string) => {
			return `${property} ${end}${property > 1 ? 's' : ''} ago`;
		};

		const minute = 60;
		const hour = minute * 60;
		const day = hour * 24;
		const month = day * 30; // Approximation
		const year = day * 365; // Approximation

		if (differenceInSeconds < minute) {
			return f(differenceInSeconds, 'second');
		} else if (differenceInSeconds < hour) {
			return f(Math.floor(differenceInSeconds / minute), 'minute');
		} else if (differenceInSeconds < day) {
			return f(Math.floor(differenceInSeconds / hour), 'hour');
		} else if (differenceInSeconds < month) {
			return f(Math.floor(differenceInSeconds / day), 'day');
		} else if (differenceInSeconds < year) {
			return f(Math.floor(differenceInSeconds / month), 'month');
		} else {
			return f(Math.floor(differenceInSeconds / year), 'year');
		}
	}

	static DaysAgo(pastDate: string | number | Date) {
		const now = new Date();
		const date = parseWithTimezone(pastDate);
		const range = now.getTime() - date.getTime();
		return Math.floor(range / (24 * 60 * 60 * 1000));
	}

	static HoursAgo(pastDate: string | number | Date) {
		const now = new Date();
		const date = parseWithTimezone(pastDate);
		const range = now.getTime() - date.getTime();
		return Math.floor(range / (60 * 60 * 1000));
	}

	static TimeSince(startDate: string | number | Date) {
		const oneSecond = 1000;
		const oneMinute = 60 * 1000;
		const oneHour = 60 * 60 * 1000;
		const oneDay = 24 * 60 * 60 * 1000;
		const oneMonth = oneDay * 30; // Approximation
		const oneYear = oneDay * 365; // Approximation

		const now = new Date();
		const date = parseWithTimezone(startDate);

		const range = Math.abs(now.getTime() - date.getTime());

		const totalYears = Math.floor(range / oneYear);
		const totalMonths = Math.floor(range / oneMonth);
		const totalDays = Math.floor(range / oneDay);
		const totalHours = Math.floor(range / oneHour);
		const totalMinutes = Math.floor(range / oneMinute);
		const totalSeconds = Math.floor(range / oneSecond);

		if (totalDays >= 1) {
			return `${totalDays} Day${totalDays > 1 ? 's' : ''}`;
		} else if (totalHours >= 1) {
			return `${totalHours} Hour${totalHours > 1 ? 's' : ''}`;
		} else if (totalMinutes >= 1) {
			return `${totalMinutes} Minute${totalMinutes > 1 ? 's' : ''}`;
		} else {
			return `${totalSeconds} Second${totalSeconds > 1 ? 's' : ''}`;
		}
	}

	static DateText(dt: string | number | Date, showTime = 0) {
		const oneDay = 24 * 60 * 60 * 1000;
		const oneHour = 60 * 60 * 1000;
		const oneMinute = 60 * 1000;
		const today = new Date();
		const date = parseWithTimezone(dt);
		const todayTime = today.getTime();
		const dateTime = date.getTime();

		const range = Math.abs(dateTime - todayTime);
		const totalHours = Math.floor(range / oneHour);
		const totalMinutes = Math.floor(range / oneMinute);

		if (dateTime > todayTime && dateTime < todayTime + oneDay) {
			if (showTime === 1) {
				return `Today at ${date.toLocaleTimeString('en-US')}`;
			} else if (showTime === 2) {
				if (dateTime > todayTime) {
					if (totalHours > 2) {
						return `Today in ${totalHours} hrs`;
					} else if (totalHours > 0) {
						return `Today in ${totalHours} hrs ${totalMinutes - totalHours * 60} min`;
					} else {
						return `Today in ${totalMinutes} min`;
					}
				} else {
					if (totalHours > 2) {
						return `${totalHours} hrs ago`;
					} else if (totalHours > 1) {
						return `${totalHours} hrs and ${totalMinutes - totalHours * 60} min ago`;
					} else if (totalMinutes > 1) {
						return `${totalMinutes} min ago`;
					} else {
						return 'few sec ago';
					}
				}
			} else {
				return 'Today';
			}
		} else if (dateTime < todayTime && dateTime > todayTime - oneDay) {
			if (showTime) {
				return `Yesterday at ${date.toLocaleTimeString('en-US')}`;
			} else {
				return 'Yesterday';
			}
		} else if (dateTime < todayTime) {
			return `${Math.floor((todayTime - dateTime) / oneDay)} days ago`;
		} else if (dateTime >= todayTime + oneDay * 2) {
			return `In ${Math.floor((dateTime - todayTime) / oneDay)} days`;
		} else if (dateTime >= todayTime + oneDay) {
			if (showTime === 1) {
				return `Tomorrow at ${date.toLocaleTimeString('en-US')}`;
			} else if (showTime === 2) {
				if (totalHours > 2) {
					return `Tomorrow in ${totalHours} hrs`;
				} else if (totalHours > 0) {
					return `Tomorrow in ${totalHours} hrs ${totalMinutes - totalHours * 60} min`;
				} else {
					return `Tomorrow ${totalMinutes} min`;
				}
			} else {
				return 'Tomorrow';
			}
		} else {
			return 'Unknown';
		}
	}
}
