export class Dates {
	static DueDays(initDate: string | number | Date, dueDate: string | number | Date) {
		const oneDay = 24 * 60 * 60 * 1000; // hours*minutes*seconds*milliseconds
		const firstDate = new Date(dueDate).getTime();
		const secondDate = new Date(initDate).getTime();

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
		const now: any = new Date().getTime();
		const pasTime: any = new Date(pastDate).getTime();
		const difference: any = now - pasTime;
		const diffDate = new Date(difference);
		const [sec, min, hr, day, month] = [diffDate.getSeconds(), diffDate.getMinutes(), diffDate.getHours(), diffDate.getDate() - 1, diffDate.getMonth()];
		const f = (property: number, end: string) => {
			// console.log(property,end)
			return `${property} ${end}${property > 1 ? 's' : ''} ago`;
		};
		// console.log(diffDate.toLocaleString());
		return month >= 1 ? f(month, 'month') : day >= 1 ? f(day, 'day') : hr >= 1 ? f(hr, 'hr') : min >= 1 ? f(min, 'min') : day >= 1 ? f(sec, 'sec') : '';
	}

	static DateText(dt: string | number | Date, showTime = 0) {
		const oneDay = 24 * 60 * 60 * 1000;
		const oneHour = 60 * 60 * 1000;
		const oneMinute = 60 * 1000;
		const today = new Date();
		const date = new Date(dt);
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
