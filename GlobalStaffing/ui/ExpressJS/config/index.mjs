import dotenv from 'dotenv';
import path from 'path';
import { fileURLToPath } from 'url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);

dotenv.config({
	path: path.resolve(__dirname, '../.env.' + process.env.NODE_ENV),
});

const config = {
	PRODUCTION: process.env.NODE_ENV === 'production',
	HOST: process.env.HOST || '127.0.0.1',
	PORT: process.env.PORT || 5557,
	GOOGLE_API_KEY: process.env.GOOGLE_API_KEY || '',
	ZAMMAD_API_URL: process.env.ZAMMAD_API_URL || '',
	ZAMMAD_API_KEY: process.env.ZAMMAR_API_KEY || '',
};

export default config;
