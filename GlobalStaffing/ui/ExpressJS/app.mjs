import bodyParser from 'body-parser';
import cors from 'cors';
import express from 'express';
import helmet from 'helmet';
import config from './config/index.mjs';
import routes from './routes/index.mjs';

const app = express();
app.use(bodyParser.json({ limit: '50mb' }));
app.use(bodyParser.urlencoded({ limit: '50mb', extended: true }));
app.use(helmet());
app.use(cors());
app.use(routes);

app.listen(config.PORT, () => {
	console.log(`Example app listening on port ${config.PORT}`);
	console.log('Production: ' + config.PRODUCTION);
});
