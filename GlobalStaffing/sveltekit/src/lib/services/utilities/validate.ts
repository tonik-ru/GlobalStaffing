import { Selectors } from './general';
import { number, Unformat } from './format';
import { Regex } from './regex';

export function Validate(parent: any, scrollToError = true) {
	let valid = true;
	let parentWrap;

	if (typeof parent == 'string') {
		parentWrap = document.getElementById(parent);
		if (!parentWrap) parentWrap = document.getElementsByClassName(parent)[0];
	} else {
		parentWrap = parent;
	}
	if (parentWrap) {
		const s = Selectors;
		const sObj = Object.values(s);
		for (const element of sObj) {
			const elements: any = parentWrap.querySelectorAll(element);
			for (const el of elements) {
				if (!el.getAttribute('data-required') || el.getAttribute('data-required') === 'false') continue;
				const elParent = el.parentElement;
				let elParentClass;
				if (elParent) {
					elParentClass = elParent.classList;
					const isSlide = el.closest('.bbPSSlide');
					if (isSlide) {
						const slideIndex = isSlide.getAttribute('data-slide');
						const activeSlide = isSlide.closest('.bbPSCont').getAttribute('data-active-slide');
						if (slideIndex != activeSlide) {
							continue;
						}
					}
					if (el.classList.contains('error')) {
						valid = false;
						continue;
					} else if (elParentClass.contains('bbInput_i') && !el.getAttribute('aria-disabled')) {
						// INPUT
						if (el['value'] == '') {
							el.classList.add('error');
							valid = false;
							continue;
						} else if (el.getAttribute('data-pattern')) {
							// el.getAttribute('pattern') is becoming string
							// making regex string to seperate parts
							let parts = /\/(.*)\/(.*)/.exec(el.getAttribute('data-pattern'));
							if (parts == null) {
								parts = /\/(.*)\/(.*)/.exec('/' + el.getAttribute('data-pattern') + '/g');
							}
							let pattern;
							if (parts && parts[1] && parts[2]) {
								pattern = new RegExp(parts[1], parts[2]); // making them actual RegexExp object to use test()
							}

							if (pattern && !pattern.test(el['value'])) {
								el.classList.add('error');
								valid = false;
								continue;
							}
						} else if (el['value'] != '' && el['type'] == 'email') {
							// EMAIL
							const email = Regex.Email();
							if (typeof email !== 'string' && !email.test(el['value'])) {
								el.classList.add('error');
								valid = false;
								continue;
							}
						} else if (el['value'] != '' && el['type'] == 'password' && el.getAttribute('validate-type') == 'pin') {
							// PIN
							const pin = Regex.Pin();
							if (typeof pin !== 'string') {
								if (!pin.test(el['value'])) {
									el.classList.add('error');
									valid = false;
									continue;
								}
							}
						} else if (el.getAttribute('aria-invalid') && el.getAttribute('aria-invalid') == 'true') {
							valid = false;
							continue;
						} else if (el['value'] != '' && el['type'] == 'password' && el.getAttribute('data-required') != 'silent') {
							// PASSWORD
							const password = Regex.Password();
							if (typeof password !== 'string' && el.getAttribute('data-required') != 'ignorePattern' && !password.test(el['value'])) {
								el.classList.add('error');
								valid = false;
								continue;
							}
							const pFields: any = parentWrap.querySelectorAll("[type='password']");
							if (pFields.length > 1) {
								// CONFIRM PASSWORD INPUT + PASSWORD FIELD
								if (pFields[pFields.length - 2]['value'] && pFields[pFields.length - 1]['value'] && pFields[pFields.length - 2]['value'] != pFields[pFields.length - 1]['value']) {
									pFields[pFields.length - 1].classList.add('error');
									valid = false;
									continue;
								}
							}
						} else if (el['value'] != '' && (el.getAttribute('data-valuemax') || el.getAttribute('data-valuemin')) && el.getAttribute('aria-current') == 'date') {
							// DATE
							const valueDate = Unformat.Date(el['value']);
							const mDate = Unformat.Date(el.getAttribute('data-valuemax'));
							if (el.getAttribute('data-valuemax')) {
								if (valueDate > mDate) {
									el.classList.add('error');
									valid = false;
									continue;
								}
							} else {
								if (valueDate < mDate) {
									el.classList.add('error');
									valid = false;
									continue;
								}
							}
						}
					} else if (elParentClass.contains('bbTextArea') && !el.getAttribute('aria-disabled')) {
						// TEXTAREA
						if (!el['value']) {
							el.classList.add('error');
							valid = false;
							continue;
						} else {
							el['value'] = el['value'].replace(/^\s+|\s+$/gm, ''); // trim spaces
							if (el['value'] == '') {
								el.classList.add('error');
								valid = false;
								continue;
							}
						}
					} else if (elParentClass.contains('bbDD') && !el.getAttribute('aria-disabled')) {
						// DROPDOWN
						if (!el.getAttribute('aria-selected') || el.getAttribute('aria-selected') == 'false' || !el.getAttribute('data-selected')) {
							el.classList.add('error');
							valid = false;
							continue;
						} else if (el.getAttribute('data-selected') && number(el.getAttribute('data-selected')) < 0) {
							el.classList.add('error');
							valid = false;
							continue;
						}
					} else if (elParentClass.contains('bbMS') && !el.getAttribute('aria-disabled')) {
						// MULTI SELECT
						if (!el.getAttribute('aria-selected') || el.getAttribute('aria-selected') == 'false' || !el.getAttribute('data-selected')) {
							el.classList.add('error');
							valid = false;
							continue;
						}
					} else if (el.classList.contains('bbToggle') && !el.getAttribute('aria-disabled')) {
						// TOGGLE
						if (!el.getAttribute('aria-checked') || el.getAttribute('aria-checked') == 'false') {
							el.classList.add('error');
							valid = false;
							continue;
						}
					} else if (el.classList.contains('bbToggleGroup') && !el.getAttribute('aria-disabled')) {
						// TOGGLE GROUP
						if (!el.getAttribute('aria-checked') || el.getAttribute('aria-checked') == 'false') {
							el.classList.add('error');
							valid = false;
							continue;
						}
					} else if (el.classList.contains('bbToggleButton')) {
						// TOGGLE BUTTON
						if (!el.getAttribute('aria-disabled')) {
							if (el.querySelectorAll('.bbTB_b.active').length == 0) {
								el.classList.add('error');
								valid = false;
							} else {
								el.classList.remove('error');
							}
							continue;
						}
					} else if (el.classList.contains('bbToggleSwitch')) {
						// TOGGLE SWITCH
						if (!el.getAttribute('aria-disabled') || el.getAttribute('aria-disabled') === 'false') {
							if (!el.getAttribute('aria-checked') || el.getAttribute('aria-checked') == 'false') {
								el.classList.add('error');
								valid = false;
							} else {
								el.classList.remove('error');
							}
							continue;
						}
					} else if (el.classList.contains('bbCB') && !el.getAttribute('aria-disabled')) {
						// CHECKBOX
						if (!el.getAttribute('aria-checked') || el.getAttribute('aria-checked') == 'false') {
							el.classList.add('error');
							valid = false;
							continue;
						}
					} else if (el.classList.contains('bbTicket')) {
						const allBBtickets = elParent.querySelectorAll('.bbTicket');
						if (allBBtickets.length > 1) {
							const selectedTicket = elParent.querySelector('.bbTicket.active');
							if (!selectedTicket) {
								el.classList.add('error');
								valid = false;
								continue;
							}
						}
					} else if (el.classList.contains('bbTG')) {
						if (!el.getAttribute('aria-selected') || el.getAttribute('aria-selected') == 'false') {
							el.classList.add('error');
							valid = false;
							continue;
						}
					} else if (el.classList.contains('bbProgress')) {
						if (Number(el.getAttribute('data-reached')) !== Number(el.getAttribute('data-minrequired'))) {
							el.classList.add('error');
							valid = false;
							continue;
						}
					} else if (el.classList.contains('bbCustomValidator') && (!el.getAttribute('aria-disabled') || el.getAttribute('aria-disabled') == 'false')) {
						// CUSTOM VALIDATOR
						if (!el.getAttribute('aria-selected') || el.getAttribute('aria-selected') == 'false') {
							el.classList.add('error');
							el.nextElementSibling.classList.add('error');
							valid = false;
							continue;
						}
					} else if (el.classList.contains('bbDaterange')) {
						// DATERANGE
						if (!el.getAttribute('data-filled') || el.getAttribute('data-filled') == 'false') {
							el.classList.add('error');
							valid = false;
							continue;
						}
					}
				}
			}
		}
		if (!valid) {
			const firstElement: any = parentWrap.querySelectorAll('.error');
			const bodyHideScroll = document.body.classList.contains('noScroll') ? true : false;
			const modalScrolling = document.querySelector('.OBoxWrapper.scrolling');
			if (bodyHideScroll && !modalScrolling) return false;

			if (scrollToError) {
				if (firstElement[0]) {
					const y = firstElement[0].getBoundingClientRect().top + window.pageYOffset - 100;
					const scrollinSubject = modalScrolling ? modalScrolling : window;
					scrollinSubject.scrollTo({ top: y, behavior: 'smooth' });
				} else {
					const y = parentWrap.getBoundingClientRect().top + window.pageYOffset - 100;
					const scrollinSubject = modalScrolling ? modalScrolling : window;
					scrollinSubject.scrollTo({ top: y, behavior: 'smooth' });
					//parentWrap.scrollIntoView({behavior: 'smooth'});
				}
			}
		}
	}
	return valid;
}

export const validateClickableTargets = (node: Event) => {
	let target: Element = node.target as Element;
	let allowClick = true;
	if (target) {
		const classesToCheck = ['bbContext', 'btn', 'bbDD', 'bbInput', 'bbToggleSwitch', 'bbClip', 'litepicker', 'bbCB', 'bbDaterange']; // Add more classes to this array as needed
		const isClassPresent = classesToCheck.some((cls) => target && (target.classList.contains(cls) || target.closest(`.${cls}`)));
		if (isClassPresent) {
			allowClick = false;
		}
	}
	if (document.getSelection()?.toString() != '') {
		allowClick = false;
	}
	return allowClick;
};
