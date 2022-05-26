const auth = (req, res, next) => {
	try {
		const { sid, lin } = req.headers;
		if (!sid || !lin || lin === 'false') {
			throw new Error('Invalid User');
		}
		next();
	} catch (err) {
		res.status(401).json({
			error: err.message,
		});
	}
};

export default auth;
