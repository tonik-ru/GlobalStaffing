import express from 'express';
import fetch from 'node-fetch';
import cors from 'cors';
// import { bbaFetch } from './fetch.mjs';

const app = express();
const port = 5557;
const production = process.env.NODE_ENV.indexOf('production') > -1;

app.get('/', (req, res) => {
	res.send('BBA Middleware ExpressJS Running');
});

app.get('/zammadGetTickets', cors(), (req, res) => {
	fetch('https://cat-fact.herokuapp.com/facts/random')
		.then((r) => r.json())
		.then((text) => res.send(text.text));
});

app.listen(port, () => {
	console.log(`Example app listening on port ${port}`);
	console.log('Production: ' + production);
});
