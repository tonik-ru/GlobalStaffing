import fetch from 'node-fetch';

export const bbaFetch = (options) => {
	console.log(options);

	// fetch('https://google.com')
	// 	.then((res) => res.text())
	// 	.then((text) => console.log(text));

	return function (req, res, next) {
		// Implement the middleware function based on the options object
		next();
	};
};
