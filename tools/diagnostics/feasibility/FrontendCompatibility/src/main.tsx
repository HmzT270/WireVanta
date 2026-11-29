import { createRoot } from 'react-dom/client';
import { Probe } from './probe';
import './styles.css';

const root = document.getElementById('root');
if (!root) throw new Error('Missing probe root.');
createRoot(root).render(<Probe />);
