import { delegate } from 'tippy.js';
import 'tippy.js/themes/translucent.css';
import 'tippy.js/dist/tippy.css';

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
});
