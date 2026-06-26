import {
  AppBar,
  Autocomplete,
  Avatar,
  Badge,
  Box,
  Divider,
  Drawer,
  IconButton,
  List,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  TextField,
  Toolbar,
  Tooltip,
  Typography,
} from '@mui/material';
import DashboardOutlinedIcon from '@mui/icons-material/DashboardOutlined';
import Inventory2OutlinedIcon from '@mui/icons-material/Inventory2Outlined';
import LocalShippingOutlinedIcon from '@mui/icons-material/LocalShippingOutlined';
import PeopleOutlinedIcon from '@mui/icons-material/PeopleOutlined';
import SettingsOutlinedIcon from '@mui/icons-material/SettingsOutlined';
import WarehouseOutlinedIcon from '@mui/icons-material/WarehouseOutlined';
import AssessmentOutlinedIcon from '@mui/icons-material/AssessmentOutlined';
import NotificationsNoneOutlinedIcon from '@mui/icons-material/NotificationsNoneOutlined';
import DarkModeOutlinedIcon from '@mui/icons-material/DarkModeOutlined';
import LightModeOutlinedIcon from '@mui/icons-material/LightModeOutlined';
import LogoutOutlinedIcon from '@mui/icons-material/LogoutOutlined';
import CategoryOutlinedIcon from '@mui/icons-material/CategoryOutlined';
import StorefrontOutlinedIcon from '@mui/icons-material/StorefrontOutlined';
import ShoppingCartOutlinedIcon from '@mui/icons-material/ShoppingCartOutlined';
import SwapHorizOutlinedIcon from '@mui/icons-material/SwapHorizOutlined';
import ChevronLeftOutlinedIcon from '@mui/icons-material/ChevronLeftOutlined';
import ChevronRightOutlinedIcon from '@mui/icons-material/ChevronRightOutlined';
import HistoryOutlinedIcon from '@mui/icons-material/HistoryOutlined';
import type { ReactNode } from 'react';
import { useEffect, useMemo, useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { apiClient, type ApiResponse } from '../api/client';
import { PageBackground } from '../components/ui/PageBackground';
import { APP_SHORT_NAME } from '../config/brand';
import { useAuth } from '../context/AuthContext';
import { useThemeMode } from '../context/ThemeModeContext';

const drawerWidthExpanded = 270;
const drawerWidthCollapsed = 76;

type NavItem = { label: string; path: string; icon: ReactNode; permission?: string };

const sections: { title: string; items: NavItem[] }[] = [
  {
    title: 'Overview',
    items: [
      { label: 'Dashboard', path: '/', icon: <DashboardOutlinedIcon />, permission: 'Dashboard.View' },
      { label: 'Reports', path: '/reports', icon: <AssessmentOutlinedIcon />, permission: 'Reports.View' },
      { label: 'Notifications', path: '/notifications', icon: <NotificationsNoneOutlinedIcon /> },
    ],
  },
  {
    title: 'Master Data',
    items: [
      { label: 'Warehouses', path: '/warehouses', icon: <WarehouseOutlinedIcon />, permission: 'Warehouse.View' },
      { label: 'Categories', path: '/categories', icon: <CategoryOutlinedIcon />, permission: 'Category.View' },
      { label: 'Suppliers', path: '/suppliers', icon: <StorefrontOutlinedIcon />, permission: 'Supplier.View' },
      { label: 'Products', path: '/products', icon: <Inventory2OutlinedIcon />, permission: 'Product.View' },
    ],
  },
  {
    title: 'Operations',
    items: [
      { label: 'Inventory', path: '/inventory', icon: <Inventory2OutlinedIcon />, permission: 'Inventory.View' },
      { label: 'Inventory Log', path: '/inventory-log', icon: <HistoryOutlinedIcon />, permission: 'Inventory.View' },
      { label: 'Purchase Orders', path: '/purchase-orders', icon: <ShoppingCartOutlinedIcon />, permission: 'Purchase.View' },
      { label: 'Goods Receipt', path: '/goods-receipts', icon: <LocalShippingOutlinedIcon />, permission: 'GoodsReceipt.View' },
      { label: 'Stock Transfers', path: '/stock-transfers', icon: <SwapHorizOutlinedIcon />, permission: 'Transfer.View' },
      { label: 'Stock Adjustments', path: '/stock-adjustments', icon: <SwapHorizOutlinedIcon />, permission: 'Transfer.View' },
    ],
  },
  {
    title: 'Administration',
    items: [
      { label: 'Users', path: '/users', icon: <PeopleOutlinedIcon />, permission: 'Users.View' },
      { label: 'Roles', path: '/roles', icon: <PeopleOutlinedIcon />, permission: 'Roles.View' },
      { label: 'Permissions', path: '/permissions', icon: <SettingsOutlinedIcon />, permission: 'Permissions.View' },
      { label: 'Audit Logs', path: '/audit-logs', icon: <AssessmentOutlinedIcon />, permission: 'Audit.View' },
      { label: 'Settings', path: '/settings', icon: <SettingsOutlinedIcon />, permission: 'Settings.View' },
      { label: 'Profile', path: '/profile', icon: <PeopleOutlinedIcon /> },
    ],
  },
];

type SearchResult = { type: string; publicId: string; label: string; detail: string };

const searchRoutes: Record<string, string> = {
  Product: '/products',
  Warehouse: '/warehouses',
  User: '/users',
  PurchaseOrder: '/purchase-orders',
};

export function AppLayout({ children }: { children: ReactNode }) {
  const { logout, authState, hasPermission } = useAuth();
  const { mode, toggleMode } = useThemeMode();
  const location = useLocation();
  const navigate = useNavigate();
  const [unread, setUnread] = useState(0);
  const [searchOptions, setSearchOptions] = useState<SearchResult[]>([]);
  const [searchInput, setSearchInput] = useState('');
  const [collapsed, setCollapsed] = useState(() => localStorage.getItem('sidebar-collapsed') === 'true');

  const drawerWidth = collapsed ? drawerWidthCollapsed : drawerWidthExpanded;

  const toggleSidebar = () => {
    setCollapsed((c) => {
      const next = !c;
      localStorage.setItem('sidebar-collapsed', String(next));
      return next;
    });
  };

  useEffect(() => {
    if (!authState?.accessToken) return;
    void apiClient.get<ApiResponse<{ count: number }>>('/notifications/unread-count')
      .then((r) => setUnread(r.data.data.count))
      .catch(() => setUnread(0));
  }, [authState?.accessToken, location.pathname]);

  useEffect(() => {
    if (searchInput.length < 2) {
      setSearchOptions([]);
      return;
    }
    const timer = setTimeout(() => {
      void apiClient.get<ApiResponse<SearchResult[]>>(`/search?q=${encodeURIComponent(searchInput)}`)
        .then((r) => setSearchOptions(r.data.data))
        .catch(() => setSearchOptions([]));
    }, 300);
    return () => clearTimeout(timer);
  }, [searchInput]);

  const visibleSections = useMemo(
    () => sections.map((s) => ({
      ...s,
      items: s.items.filter((item) => !item.permission || hasPermission(item.permission)),
    })).filter((s) => s.items.length > 0),
    [hasPermission],
  );

  const initials = authState?.userName?.slice(0, 2).toUpperCase() ?? 'U';

  return (
    <Box sx={{ display: 'flex', minHeight: '100vh', bgcolor: 'background.default' }}>
      <AppBar position="fixed" elevation={0} sx={{ zIndex: (t) => t.zIndex.drawer + 1, bgcolor: 'background.paper', color: 'text.primary', borderBottom: 1, borderColor: 'divider' }}>
        <Toolbar sx={{ justifyContent: 'space-between', gap: 2 }}>
          <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5, minWidth: collapsed ? 56 : 200 }}>
            <Box sx={{ width: 36, height: 36, borderRadius: 2, background: 'linear-gradient(135deg, #0d9488, #0f766e)', color: '#fff', display: 'grid', placeItems: 'center', fontWeight: 800, fontSize: 13 }}>SP</Box>
            {!collapsed && (
              <Box sx={{ display: { xs: 'none', sm: 'block' } }}>
                <Typography variant="h6" sx={{ lineHeight: 1.1 }}>{APP_SHORT_NAME}</Typography>
                <Typography variant="caption" color="text.secondary">{authState?.userName}</Typography>
              </Box>
            )}
          </Box>
          <Autocomplete
            size="small"
            sx={{ flex: 1, maxWidth: 480, display: { xs: 'none', md: 'block' } }}
            options={searchOptions}
            getOptionLabel={(o) => `${o.type}: ${o.label}`}
            onInputChange={(_, v) => setSearchInput(v)}
            onChange={(_, v) => {
              if (v) {
                const route = searchRoutes[v.type];
                if (route) navigate(route);
              }
            }}
            renderInput={(params) => <TextField {...params} placeholder="Global search (products, warehouses, users, POs…)" />}
          />
          <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
            <Tooltip title={mode === 'light' ? 'Switch to dark mode (saved for next visit)' : 'Switch to light mode (saved for next visit)'}>
              <IconButton onClick={toggleMode} color="inherit">
                {mode === 'light' ? <DarkModeOutlinedIcon /> : <LightModeOutlinedIcon />}
              </IconButton>
            </Tooltip>
            <IconButton component={Link} to="/notifications" color="inherit">
              <Badge badgeContent={unread} color="error"><NotificationsNoneOutlinedIcon /></Badge>
            </IconButton>
            <IconButton component={Link} to="/profile" color="inherit">
              <Avatar sx={{ width: 32, height: 32, bgcolor: 'primary.main', fontSize: 14 }}>{initials}</Avatar>
            </IconButton>
            <Tooltip title="Logout">
              <IconButton onClick={() => void logout()} color="inherit"><LogoutOutlinedIcon /></IconButton>
            </Tooltip>
          </Box>
        </Toolbar>
      </AppBar>

      <Drawer variant="permanent" sx={{ width: drawerWidth, flexShrink: 0, transition: 'width 0.2s', '& .MuiDrawer-paper': { width: drawerWidth, boxSizing: 'border-box', mt: 8, bgcolor: mode === 'dark' ? '#0f172a' : 'background.paper', color: 'text.primary', transition: 'width 0.2s', overflowX: 'hidden' } }}>
        <Box sx={{ display: 'flex', justifyContent: collapsed ? 'center' : 'flex-end', px: 1, pt: 1 }}>
          <Tooltip title={collapsed ? 'Expand sidebar' : 'Collapse sidebar'}>
            <IconButton size="small" onClick={toggleSidebar}>
              {collapsed ? <ChevronRightOutlinedIcon /> : <ChevronLeftOutlinedIcon />}
            </IconButton>
          </Tooltip>
        </Box>
        <Box sx={{ overflow: 'auto', py: 1 }}>
          {visibleSections.map((section) => (
            <Box key={section.title} sx={{ mb: 1 }}>
              {!collapsed && (
                <Typography variant="overline" sx={{ px: 2.5, color: 'text.secondary', fontWeight: 700 }}>{section.title}</Typography>
              )}
              <List dense>
                {section.items.map((item) => (
                  <Tooltip key={item.path} title={collapsed ? item.label : ''} placement="right">
                    <ListItemButton component={Link} to={item.path} selected={location.pathname === item.path}
                      sx={{ mx: 1, borderRadius: 2, mb: 0.3, justifyContent: collapsed ? 'center' : 'flex-start', px: collapsed ? 1 : 2 }}>
                      <ListItemIcon sx={{ minWidth: collapsed ? 0 : 38, color: 'text.secondary', justifyContent: 'center' }}>{item.icon}</ListItemIcon>
                      {!collapsed && (
                        <ListItemText primary={item.label} slotProps={{ primary: { sx: { fontSize: 14, fontWeight: 600 } } }} />
                      )}
                    </ListItemButton>
                  </Tooltip>
                ))}
              </List>
              {!collapsed && <Divider sx={{ my: 1 }} />}
            </Box>
          ))}
        </Box>
      </Drawer>

      <Box component="main" sx={{ flexGrow: 1, mt: 8, width: `calc(100% - ${drawerWidth}px)`, transition: 'width 0.2s' }}>
        <PageBackground sx={{ p: { xs: 2, md: 3 }, minHeight: 'calc(100vh - 64px)' }}>
          {children}
        </PageBackground>
      </Box>
    </Box>
  );
}
