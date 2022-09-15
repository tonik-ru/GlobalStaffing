import { Selectors } from './general';
import { Unformat } from './format';
import { Regex } from './regex';

export function Validate(parent: string | object) {
	let valid = true;
	let parentWrap;

	if (typeof parent == 'string') {
		parentWrap = document.getElementById(parent);
		if (!parentWrap) parentWrap = document.getElementsByClassName(parent)[0];
	} else {
		parentWrap = parent;
    }
    
	if (parentWrap) {
		let s = Selectors;
		let sObj = Object.values(s);
		for (let element of sObj) {
			let elements = parentWrap.querySelectorAll(element);
			for (let el of elements) {
				if (!el.getAttribute('aria-required') || el.getAttribute('aria-required') === 'false') continue;
				let elParent = el.parentElement;
				let elParentClass;
                if (elParent) {
                    elParentClass = elParent.classList;
                    if (el.classList.contains('error')) {
                        valid = false;
                        continue;
                    } else if (elParentClass.contains('bbInput_i') && !el.getAttribute('aria-disabled')) {
                        // INPUT
                        if (el['value'] == '') {
                            el.classList.add('error');
                            valid = false;
                            continue;
                        } else if (el.getAttribute('pattern')) {
                            // el.getAttribute('pattern') is becoming string
                            // making regex string to seperate parts
                            var parts = /\/(.*)\/(.*)/.exec(el.getAttribute('pattern'));
                            if (parts == null){
                                parts = /\/(.*)\/(.*)/.exec("/" + el.getAttribute('pattern') + "/g");
                            }
                            var pattern = new RegExp(parts[1], parts[2]); // making them actual RegexExp object to use test()

                            if (!pattern.test(el['value'])) {
                                el.classList.add('error');
                                valid = false;
                                continue;
                            }
                            
                            
                        } else if (el['value'] != '' && el['type'] == 'email') {
                            // EMAIL
                            if (!Regex.Email().test(el['value'])) {
                                el.classList.add('error');
                                valid = false;
                                continue;
                            }
                        } else if (el['value'] != '' && el['type'] == 'password' && el.getAttribute('validate-type') == 'pin') {
                            // PIN
                            if (!Regex.Pin().test(el['value'])) {
                                el.classList.add('error');
                                valid = false;
                                continue;
                            }
                        } else if (el.getAttribute('aria-invalid') && el.getAttribute('aria-invalid') == 'true') {
                            valid = false;
                            continue;
                        } else if (el['value'] != '' && el['type'] == 'password' && el.getAttribute('aria-required') != 'silent') {
                            // PASSWORD
                            if (el.getAttribute('aria-required') != 'ignorePattern' && !Regex.Password().test(el['value'])) {
                                el.classList.add('error');
                                valid = false;
                                continue;
                            }
                            let pFields = parentWrap.querySelectorAll("[type='password']");
                            if (pFields.length > 1) {
                                // CONFIRM PASSWORD INPUT + PASSWORD FIELD
                                if (pFields[pFields.length - 2]['value'] && pFields[pFields.length - 1]['value'] && pFields[pFields.length - 2]['value'] != pFields[pFields.length - 1]['value']) {
                                    pFields[pFields.length - 1].classList.add('error');
                                    valid = false;
                                    continue;
                                }
                            }
                        } else if (el['value'] != '' && (el.getAttribute('aria-valuemax') || el.getAttribute('aria-valuemin')) && el.getAttribute('aria-current') == 'date') {
                            // DATE
                            let valueDate = Unformat.Date(el['value']);
                            let mDate = Unformat.Date(el.getAttribute('aria-valuemax'));
                            if (el.getAttribute('aria-valuemax')) {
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
                        }else{
                            el['value'] = el['value'].replace(/^\s+|\s+$/gm,''); // trim spaces
                            if (el['value'] == "") {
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
                    } else if (el.classList.contains('bbCB') && !el.getAttribute('aria-disabled')) {
                        // CHECKBOX
                        if (!el.getAttribute('aria-checked') || el.getAttribute('aria-checked') == 'false') {
                            el.classList.add('error');
                            valid = false;
                            continue;
                        }
                    } else if (el.classList.contains('bbTicket')) {
                        let allBBtickets = elParent.querySelectorAll('.bbTicket');
                        if (allBBtickets.length > 1) {
                            let selectedTicket = elParent.querySelector('.bbTicket.active');
                            if (!selectedTicket) {
                                el.classList.add('error');
                                valid = false;
                                continue;
                            }
                        }
                    } else if (el.classList.contains("bbTG")) {
                        if (!el.getAttribute('aria-selected') || el.getAttribute('aria-selected') == 'false') {
                            el.classList.add('error');
                            valid = false;
                            continue;
                        } else {
                            el.classList.remove('error');
                            valid = true;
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
					}
				}
			}
		}
		if (!valid) {
			let firstElement: any = parentWrap.querySelectorAll('.error');
            let bodyHideScroll = document.body.classList.contains('hideScrollBar') ? true : false;
            let modalScrolling = document.querySelector(".OBoxWrapper.scrolling");
			if (bodyHideScroll && !modalScrolling) return;

			if (firstElement[0]) {
                const y = firstElement[0].getBoundingClientRect().top + window.pageYOffset - 100;
                let scrollinSubject = modalScrolling ? modalScrolling : window;
				scrollinSubject.scrollTo({ top: y, behavior: 'smooth' });
			} else {
                const y = parentWrap.getBoundingClientRect().top + window.pageYOffset - 100;
                let scrollinSubject = modalScrolling ? modalScrolling : window;
				scrollinSubject.scrollTo({ top: y, behavior: 'smooth' });
				//parentWrap.scrollIntoView({behavior: 'smooth'});
			}
		}
	}
	return valid;
}
