import { delegate } from 'tippy.js';
import 'tippy.js/themes/translucent.css';
import 'tippy.js/dist/tippy.css';

const referencesSet = new Set();
const hidratePoppers = () => {
	setTimeout(() => {
	const references = Array.from(referencesSet);
	references.forEach((reference) => {
		const [referenceClass, popperID] = reference.split('!!!');
		const referenceElement = document.querySelector(`.${referenceClass}`);
		if (!referenceElement) {
			const popper = document.querySelector(`#${popperID}`);
			if (popper) {
				popper.remove();
			}
		}
		});
	}, 50);
}

delegate('body', {
	// this is parent component, will work all over body

	target: '[data-tip]', // this is child selector
	content: (reference) => {
		return reference.getAttribute('data-tip') || '';
	},
	animation: false,
	theme: 'dark',
	interactive: false,
	allowHTML: false,
	appendTo: document.body,
	onCreate(instance) {
		const referenceClass = instance?.reference?.classList[instance?.reference?.classList?.length - 1] ?? "";
		const popperID = instance?.popper?.id ?? "";
		if (!referencesSet.has(`${referenceClass}!!!${popperID}`)) {
			referencesSet.add(`${referenceClass}!!!${popperID}`);
		}
		hidratePoppers();
	},
	onAfterUpdate(instance) {
		const referenceClass = instance?.reference?.classList[instance?.reference?.classList?.length - 1] ?? "";
		const popperID = instance?.popper?.id ?? "";
		if (!referencesSet.has(`${referenceClass}!!!${popperID}`)) {
			referencesSet.add(`${referenceClass}!!!${popperID}`);
		}
		hidratePoppers();
	},
	onMount(instance) {
		if (!instance.reference['dataset'].tip && !instance.reference['dataset'].btip) {
			instance.destroy();
			return;
		}
		instance.setContent(instance.reference['dataset'].tip);
		if (instance.props.content == '') {
			instance.hide(); // hide if no text value has in target
		}
		if (instance.reference['dataset'].btip) {
			instance.popper.classList.add('tip-hasmore');
		}
	},
	onHidden(instance) {
		// Check if reference element still exists in DOM
		if (!document.body.contains(instance.reference)) {
			instance.destroy();
		}
	},
	onDestroy(instance) {
		// Ensure the tooltip element is removed from DOM
		if (instance.popper && instance.popper.parentNode) {
			instance.popper.parentNode.removeChild(instance.popper);
		}
	}
});
/* we can have multiple styled and selector */

delegate('body', {
	target: '[data-tip-interact]',
	theme: 'dark',
	interactive: true,
	delay: [0, 300], // Optional: delay hiding to allow mouse movement
	hideOnClick: false, // Optional: prevent 
	content: (reference) => {
		return reference.getAttribute('data-tip-interact') || '';
	},
	animation: 'scale',
	onHidden(instance) {
		// Check if reference element still exists in DOM
		if (!document.body.contains(instance.reference)) {
			instance.destroy();
		}
	},
	onDestroy(instance) {
		// Ensure the tooltip element is removed from DOM
		if (instance.popper && instance.popper.parentNode) {
			instance.popper.parentNode.removeChild(instance.popper);
		}
	}
});
