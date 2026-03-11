import { BrowserRouter, Routes, Route } from 'react-router-dom';
import Layout from './components/Layout';
import Dashboard from './pages/Dashboard';
import Contracts from './pages/Contracts';
import Nominations from './pages/Nominations';
import Movements from './pages/Movements';
import Accounting from './pages/Accounting';

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route element={<Layout />}>
          <Route path="/" element={<Dashboard />} />
          <Route path="/contracts" element={<Contracts />} />
          <Route path="/nominations" element={<Nominations />} />
          <Route path="/movements" element={<Movements />} />
          <Route path="/accounting" element={<Accounting />} />
        </Route>
      </Routes>
    </BrowserRouter>
  );
}
