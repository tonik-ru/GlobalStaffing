import bodyParser from 'body-parser';
import cors from 'cors';
import express from 'express';
import helmet from 'helmet';
import fetch from 'node-fetch';
import config from './config/index.mjs';
import routes from './routes/index.mjs';

const app = express();
app.use(bodyParser.urlencoded({ extended: false }));
app.use(bodyParser.json());
app.use(helmet());

app.use(routes);

// app.get('/', (req, res) => {
// 	res.send('BBA Middleware ExpressJS Running');
// });

// app.get('/zammadGetTickets', cors(), (req, res) => {
// 	fetch('https://cat-fact.herokuapp.com/facts/random')
// 		.then((r) => r.json())
// 		.then((text) => res.send(text.text));
// });

app.listen(config.PORT, () => {
	console.log(`Example app listening on port ${config.PORT}`);
	console.log('Production: ' + config.PRODUCTION);
});
