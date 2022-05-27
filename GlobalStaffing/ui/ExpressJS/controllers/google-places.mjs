import bbaFetch from '../helpers/fetch.mjs';
import config from '../config/index.mjs';

const controller = {
	getPlaces: async (req, res) => {
		const response = await bbaFetch(`https://maps.googleapis.com/maps/api/place/textsearch/json?rankby=distance&query=restaurant&location=32.715736,-117.161087&key=${config.GOOGLE_API_KEY}`);
		res.status(response.status).send({ code: response.status, data: response.data, error: response.error });
	},
};

export default controller;
