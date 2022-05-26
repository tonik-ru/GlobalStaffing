import axios from 'axios';
import config from '../config/index.mjs';

const controller = {
	getPlaces: async (req, res) => {
		try {
			const response = await axios.get(`https://maps.googleapis.com/maps/api/place/textsearch/json?rankby=distance&query=restaurant&location=32.715736,-117.161087&key=${config.GOOGLE_API_KEY}`);
			res.send(response.data.results);
		} catch (err) {
			res.status(500).send(err.message);
		}
	},
};

export default controller;
