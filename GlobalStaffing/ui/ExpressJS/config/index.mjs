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
	NODE_ENV: process.env.NODE_ENV || 'development',
	HOST: process.env.HOST || '127.0.0.1',
	PORT: process.env.PORT || 5557,
};

export default config;
