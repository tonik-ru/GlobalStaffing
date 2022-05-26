const auth = (req, res, next) => {
	try {
		const { sid, isLoggedIn } = req.headers;
		if (!sid || !isLoggedIn) {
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
